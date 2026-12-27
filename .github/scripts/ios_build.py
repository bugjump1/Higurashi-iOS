"""Plan a resumable iOS build. Only the Actions API is queried; no scripts from artifacts run here."""
import hashlib
import json
import os
from pathlib import Path
import plistlib
import re
import subprocess
import sys
import tempfile
import zlib
from urllib.parse import urlencode
from xml.parsers.expat import ExpatError
from zipfile import BadZipFile, ZipFile

INVALID_ARTIFACT = (BadZipFile, ValueError, OSError, plistlib.InvalidFileException, ExpatError,
                    EOFError, zlib.error, RuntimeError)
EPISODES = tuple(f"{i:02d}" for i in range(1, 9))


def chapters(selection):
    if selection == "all":
        return EPISODES
    if selection not in EPISODES:
        raise ValueError("Invalid chapter selection")
    return (selection,)


def output(name, value):
    with open(os.environ["GITHUB_OUTPUT"], "a", encoding="utf-8") as f:
        print(f"{name}={value}", file=f)


def api(path):
    result = subprocess.run(
        ["gh", "api", f"repos/{os.environ['GITHUB_REPOSITORY']}/actions/{path}"],
        check=True, capture_output=True, text=True, timeout=30,
    )
    return json.loads(result.stdout)


def artifacts(run_id):
    return api(f"runs/{run_id}/artifacts?per_page=100")["artifacts"]


def bundle_id(env, ep):
    value = env.get("BUNDLE_IDENTIFIER", "").strip()
    if value and (env["CHAPTER_NUMBER"] == "all" or not re.fullmatch(r"[a-zA-Z0-9.-]+", value)):
        raise ValueError("Invalid custom bundle identifier")
    return value or f"com.bugjump.higurashi.ep{ep}"


def batch_key(env):
    selection = env["CHAPTER_NUMBER"]
    parts = ["ios-v1", env["GITHUB_SHA"], selection, env["APP_VERSION"]]
    # Icons live in secrets, outside the commit. Only fingerprint the selected chapters.
    for ep in chapters(selection):
        parts.append(bundle_id(env, ep))
        parts.append(env["ICON_" + ep + "_1"] + env["ICON_" + ep + "_2"])
    return hashlib.sha256(json.dumps(parts).encode()).hexdigest()


def reusable(run, env):
    return (run["status"] == "completed" and run["event"] == "workflow_dispatch"
            and run["head_sha"] == env["GITHUB_SHA"]
            and run["head_branch"] == env["GITHUB_REF_NAME"]
            and (run.get("head_repository") or {}).get("full_name") == env["GITHUB_REPOSITORY"]
            and run["run_number"] < int(env["GITHUB_RUN_NUMBER"]))


def find_batch(env, key):
    # A full rerun of this run can also use artifacts left by an earlier attempt.
    current = int(env["GITHUB_RUN_ID"])
    candidates = [current] if int(env["GITHUB_RUN_ATTEMPT"]) > 1 else []
    query = urlencode(dict(event="workflow_dispatch", head_sha=env["GITHUB_SHA"], per_page=30))
    runs = api(f"workflows/ios-unsigned.yml/runs?{query}")["workflow_runs"]
    for run in sorted(runs, key=lambda r: r["run_number"], reverse=True):
        if not reusable(run, env):
            continue
        if run["conclusion"] == "success":
            break
        if run["conclusion"] in ("failure", "cancelled", "timed_out"):
            candidates.append(run["id"])
    pattern = re.compile(rf"Higurashi-(0[1-8])-{key}-b([1-9][0-9]*)-(IPA|XcodeProject)-intermediate")
    sources = {}
    chosen = None
    for run_id in candidates:
        found = {}
        try:
            items = artifacts(run_id)
        except (subprocess.SubprocessError, OSError, ValueError, KeyError) as error:
            print(f"::warning::Cannot list run {run_id} ({type(error).__name__})")
            continue
        for artifact in items:
            match = pattern.fullmatch(artifact["name"])
            if not match or artifact["expired"] or artifact["size_in_bytes"] <= 0:
                continue
            ep, build, kind = match.groups()
            if ep in chapters(env["CHAPTER_NUMBER"]):
                found.setdefault(build, {}).setdefault(ep, {})[kind] = str(run_id)
        if not found:
            continue
        # A retry can itself be interrupted before all artifacts have been copied.
        # Fill gaps from earlier attempts of that build only, newest first.
        if chosen is None:
            chosen = max(found, key=int)
        if chosen not in found:
            break
        for ep, kinds in found[chosen].items():
            for kind, source in kinds.items():
                sources.setdefault(ep, {}).setdefault(kind, source)
        if all("IPA" in sources.get(ep, {}) for ep in chapters(env["CHAPTER_NUMBER"])):
            break
    return chosen or env["GITHUB_RUN_NUMBER"], sources


def plan(env):
    key = batch_key(env)
    build, sources = env["GITHUB_RUN_NUMBER"], {}
    if env.get("REUSE_PREVIOUS", "").lower() != "false":
        try:
            build, sources = find_batch(env, key)
        except (subprocess.SubprocessError, OSError, ValueError, KeyError) as error:
            print(f"::warning::Previous build unavailable ({type(error).__name__}). Starting fresh.")
    batch = f"{key}-b{build}"
    include = []
    for ep in chapters(env["CHAPTER_NUMBER"]):
        available = sources.get(ep, {})
        include.append(dict(chapter_number=ep, bundle=bundle_id(env, ep), ipa=available.get("IPA", ""),
                            project=available.get("XcodeProject", "")))
    output("batch", batch)
    output("build", build)
    output("matrix", json.dumps({"include": include}, separators=(",", ":")))
    print(f"Build {build}. Sources: {include}")
    if env.get("GITHUB_STEP_SUMMARY"):
        with open(env["GITHUB_STEP_SUMMARY"], "a", encoding="utf-8") as f:
            print(f"### Planned iOS build {build} · {env['GITHUB_SHA'][:12]}", file=f)
            print("\n| Chapter | IPA source run | Xcode source run |\n|---|---|---|", file=f)
            for row in include:
                print(f"| {row['chapter_number']} | {row['ipa'] or '—'} | {row['project'] or '—'} |", file=f)


def pending(env):
    # Recheck on the Mac too: a GitHub 're-run failed jobs' can skip the planner.
    names = {a["name"] for a in artifacts(env["GITHUB_RUN_ID"]) if not a["expired"]}
    todo = []
    for ep in chapters(env["CHAPTER_NUMBER"]):
        prefix = f"Higurashi-{ep}-{env['BATCH']}-"
        if prefix + "IPA-intermediate" in names:
            print(f"EP{ep}: IPA already available")
        elif prefix + "XcodeProject-intermediate" in names:
            todo.append(ep)
        else:
            print(f"::warning::EP{ep}: no exported project. Final collection will report it missing.")
    output("pending", json.dumps(todo, separators=(",", ":")))
    print(f"Chapters to compile: {todo}")


def verify_ipa(path, bundle, version, build):
    with ZipFile(path) as archive:
        infos = [n for n in archive.namelist() if re.fullmatch(r"Payload/[^/]+\.app/Info\.plist", n)]
        if len(infos) != 1 or archive.testzip() is not None:
            raise ValueError("Invalid IPA archive")
        info = plistlib.loads(archive.read(infos[0]))
        expected = {"CFBundleIdentifier": bundle, "CFBundleShortVersionString": version,
                    "CFBundleVersion": build}
        if not isinstance(info, dict) or any(str(info.get(k)) != v for k, v in expected.items()):
            raise ValueError(f"Unexpected bundle or version in {path.name}")
        executable = info.get("CFBundleExecutable")
        app_dir = infos[0].rsplit("/", 1)[0]
        if not isinstance(executable, str) or not executable or "/" in executable:
            raise ValueError("Invalid app executable name")
        binary = f"{app_dir}/{executable}"
        if binary not in archive.namelist() or archive.getinfo(binary).file_size == 0:
            raise ValueError("Missing app executable")


def locate_project(root):
    """Find one Unity app project under at most two enclosing directories."""
    root = Path(root).resolve(strict=True)
    if not root.is_dir():
        raise ValueError(f"Expected an artifact directory: {root}")
    candidates = []
    visited = []
    for directory, dirs, _ in os.walk(root):
        parent = Path(directory)
        relative = parent.relative_to(root)
        if len(visited) < 16:
            visited.append(str(relative))
        if "Unity-iPhone.xcodeproj" in dirs:
            candidates.append(parent / "Unity-iPhone.xcodeproj")
        if len(relative.parts) >= 2:
            dirs.clear()
        else:
            dirs[:] = sorted(d for d in dirs if not d.endswith(".xcodeproj"))

    if not candidates:
        raise ValueError(f"No Unity-iPhone.xcodeproj under {root}; searched {visited}")
    if len(candidates) != 1:
        raise ValueError(f"Multiple Unity-iPhone projects: {[str(p) for p in candidates]}")
    project = candidates[0]
    if project.is_symlink() or any(c in str(project) for c in "\r\n"):
        raise ValueError(f"Invalid Unity-iPhone project path: {project!r}")
    for file in (project / "project.pbxproj", project.parent / "Info.plist"):
        if file.is_symlink() or not file.is_file() or not file.stat().st_size:
            raise ValueError(f"Missing or empty Xcode file: {file}")
    return project


def release_bundle_id(project):
    # Unity writes the app, tests and framework configurations to the same pbxproj.
    # Only the app Release configuration uses the adjacent, top-level Info.plist.
    text = (project / "project.pbxproj").read_text(encoding="utf-8")
    matches = []
    for block in re.split(r"\bisa\s*=\s*XCBuildConfiguration\s*;", text)[1:]:
        fields = dict(re.findall(
            r'^\s*(INFOPLIST_FILE|PRODUCT_BUNDLE_IDENTIFIER|name)\s*=\s*"?([^";\n]+?)"?\s*;',
            block, flags=re.MULTILINE))
        if fields.get("name") == "Release" and fields.get("INFOPLIST_FILE") == "Info.plist":
            matches.append(fields.get("PRODUCT_BUNDLE_IDENTIFIER"))
    if len(matches) != 1 or not matches[0]:
        raise ValueError("Cannot identify a unique app Release bundle identifier")
    return matches[0]


def verify_project(project, bundle, version, build):
    info = plistlib.loads((project.parent / "Info.plist").read_bytes())
    if not isinstance(info, dict):
        raise ValueError("Invalid Xcode metadata")
    for field, expected in (("CFBundleVersion", build), ("CFBundleShortVersionString", version),
                            ("CFBundleIdentifier", bundle)):
        actual = str(info.get(field, ""))
        if field == "CFBundleIdentifier" and actual in (
                "$(PRODUCT_BUNDLE_IDENTIFIER)", "${PRODUCT_BUNDLE_IDENTIFIER}"):
            actual = release_bundle_id(project)
        if actual != expected:
            raise ValueError(f"Xcode project {field} mismatch")


def restore(env):
    ep = env["CHAPTER_NUMBER"]
    bundle = bundle_id(env, ep)
    for kind, run in (("IPA", env["IPA_RUN"]), ("XcodeProject", env["PROJECT_RUN"])):
        if not run:
            continue
        name = f"Higurashi-{ep}-{env['BATCH']}-{kind}-intermediate"
        try:
            # Do not mix partially downloaded files with a fresh Unity export.
            with tempfile.TemporaryDirectory(dir=".") as work:
                subprocess.run(["gh", "run", "download", run, "-R", env["GITHUB_REPOSITORY"],
                                "--name", name, "--dir", work], timeout=600, check=True)
                if kind == "IPA":
                    path = Path(work) / f"Higurashi-{ep}-iOS-unsigned.ipa"
                    verify_ipa(path, bundle, env["APP_VERSION"], env["BUILD_NUMBER"])
                    Path("restored").mkdir(exist_ok=True)
                    path.rename(Path("restored") / path.name)
                else:
                    project = locate_project(work)
                    verify_project(project, bundle, env["APP_VERSION"], env["BUILD_NUMBER"])
                    print(f"EP{ep}: verified {project.relative_to(Path(work).resolve())}")
                    Path("build").mkdir(exist_ok=True)
                    Path(work).rename("build/iOS")
            output("kind", kind)
            print(f"EP{ep}: restored {kind} from run {run}")
            return
        except INVALID_ARTIFACT + (subprocess.SubprocessError,) as error:
            print(f"::warning::EP{ep} cannot restore {kind} ({error}); falling back.")
    output("kind", "export")
    print(f"EP{ep}: fresh Unity export")


def collect(env):
    missing = []
    present = []
    for ep in chapters(env["CHAPTER_NUMBER"]):
        path = Path("release") / f"Higurashi-{ep}-iOS-unsigned.ipa"
        bundle = bundle_id(env, ep)
        try:
            verify_ipa(path, bundle, env["APP_VERSION"], env["BUILD_NUMBER"])
        except INVALID_ARTIFACT as exc:
            print(f"::error::EP{ep}: {exc}")
            missing.append(ep)
        else:
            Path("verified").mkdir(exist_ok=True)
            path.rename(Path("verified") / path.name)
            present.append(ep)
    output("present", ",".join(present))
    output("missing", ",".join(missing))
    with open(env["GITHUB_STEP_SUMMARY"], "a", encoding="utf-8") as f:
        print(f"### Build {env['BUILD_NUMBER']} · {env['GITHUB_SHA'][:12]}", file=f)
        print(f"\n- IPA: {', '.join(present) or 'none'}\n- Missing: {', '.join(missing) or 'none'}", file=f)


if __name__ == "__main__":
    if sys.argv[1] == "locate":
        try:
            print(locate_project(sys.argv[2]))
        except (OSError, ValueError) as error:
            sys.exit(f"Cannot locate exported Xcode project: {error}")
    else:
        commands = {"plan": plan, "restore": restore, "pending": pending, "collect": collect}
        commands[sys.argv[1]](os.environ)
