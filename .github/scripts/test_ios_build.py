"""Offline tests for .github/workflows/ios-unsigned.yml (no token or Apple tools needed)."""
import json
import os
from pathlib import Path
import plistlib
import subprocess
import sys
import tempfile
import unittest
from unittest.mock import patch
from zipfile import ZipFile

import ios_build as ci


def write_ipa(directory, ep, build="42", version="1.2.3", bundle=None):
    path = Path(directory) / f"Higurashi-{ep}-iOS-unsigned.ipa"
    path.parent.mkdir(exist_ok=True)
    with ZipFile(path, "w") as archive:
        info = dict(CFBundleIdentifier=bundle or f"com.bugjump.higurashi.ep{ep}",
                    CFBundleVersion=build, CFBundleShortVersionString=version, CFBundleExecutable="Chapter")
        archive.writestr("Payload/Chapter.app/Chapter", b"test fixture")
        archive.writestr("Payload/Chapter.app/Info.plist", plistlib.dumps(info, fmt=plistlib.FMT_BINARY))
    return path


def write_project(root, ep="02", **overrides):
    project = Path(root) / "Unity-iPhone.xcodeproj"
    project.mkdir(parents=True, exist_ok=True)
    info = dict(CFBundleVersion="42", CFBundleShortVersionString="1.2.3",
                CFBundleIdentifier=f"com.bugjump.higurashi.ep{ep}")
    info.update(overrides)
    (project.parent / "Info.plist").write_bytes(plistlib.dumps(info))
    (project / "project.pbxproj").write_text("project")
    return project


def app_config(name, plist, bundle):
    return f"""isa = XCBuildConfiguration;
        buildSettings = {{
            INFOPLIST_FILE = "{plist}";
            PRODUCT_BUNDLE_IDENTIFIER = {bundle};
        }};
        name = {name};
    """


class ProjectLayoutTests(unittest.TestCase):
    def setUp(self):
        temp = tempfile.TemporaryDirectory()
        self.addCleanup(temp.cleanup)
        self.root = Path(temp.name).resolve() / "chapter with spaces"
        self.root.mkdir()

    def locate_cli(self):
        return subprocess.run([sys.executable, "-B", ci.__file__, "locate", str(self.root)],
                              capture_output=True, text=True)

    def test_flat_project(self):
        project = write_project(self.root)
        self.assertEqual(ci.locate_project(self.root), project)

    def test_run_119_nested_project_and_release_identifier(self):
        for placeholder in ("$(PRODUCT_BUNDLE_IDENTIFIER)", "${PRODUCT_BUNDLE_IDENTIFIER}"):
            with self.subTest(placeholder=placeholder):
                project = write_project(self.root / "iOS", CFBundleIdentifier=placeholder)
                (project / "project.pbxproj").write_text(
                    app_config("Debug", "Info.plist", "debug.app") +
                    app_config("Release", "Info.plist", '"com.bugjump.higurashi.ep02"') +
                    app_config("Release", "UnityFramework/Info.plist", "com.unity3d.framework"))
                result = self.locate_cli()
                self.assertEqual(result.returncode, 0, result.stderr)
                self.assertEqual(Path(result.stdout.strip()), project)
                ci.verify_project(project, "com.bugjump.higurashi.ep02", "1.2.3", "42")
                with self.assertRaisesRegex(ValueError, "CFBundleIdentifier"):
                    ci.verify_project(project, "debug.app", "1.2.3", "42")

    def test_wrapped_and_too_deep_layouts(self):
        project = write_project(self.root / "export" / "iOS")
        self.assertEqual(ci.locate_project(self.root), project)
        with self.assertRaisesRegex(ValueError, "No Unity-iPhone"):
            ci.locate_project(self.root.parent)

    def test_no_project_diagnostic(self):
        (self.root / "iOS").mkdir()
        result = self.locate_cli()
        self.assertNotEqual(result.returncode, 0)
        self.assertIn("iOS", result.stderr)
        self.assertEqual(result.stdout, "")

    def test_plist_must_be_next_to_project(self):
        write_project(self.root / "iOS")
        (self.root / "iOS/Info.plist").rename(self.root / "Info.plist")
        with self.assertRaisesRegex(ValueError, "Info.plist"):
            ci.locate_project(self.root)

    def test_missing_or_empty_project_file(self):
        pbx = write_project(self.root / "iOS") / "project.pbxproj"
        pbx.write_bytes(b"")
        with self.assertRaisesRegex(ValueError, "project.pbxproj"):
            ci.locate_project(self.root)
        pbx.unlink()
        with self.assertRaisesRegex(ValueError, "project.pbxproj"):
            ci.locate_project(self.root)

    def test_ambiguous_projects_are_rejected(self):
        write_project(self.root)
        write_project(self.root / "iOS")
        with self.assertRaisesRegex(ValueError, "Multiple Unity-iPhone"):
            ci.locate_project(self.root)

    def test_missing_or_ambiguous_app_configurations_are_rejected(self):
        project = write_project(self.root / "iOS", CFBundleIdentifier="$(PRODUCT_BUNDLE_IDENTIFIER)")
        for count in (0, 2):
            (project / "project.pbxproj").write_text(
                app_config("Debug", "Info.plist", "debug.app") +
                app_config("Release", "Info.plist", "custom.app") * count)
            with self.assertRaisesRegex(ValueError, "unique app Release"):
                ci.verify_project(project, "custom.app", "1.2.3", "42")

    def test_mismatched_nested_metadata(self):
        project = write_project(self.root / "iOS")
        for bundle, version, build in [("other.app", "1.2.3", "42"),
                                       ("com.bugjump.higurashi.ep02", "1.2.4", "42"),
                                       ("com.bugjump.higurashi.ep02", "1.2.3", "43")]:
            with self.assertRaisesRegex(ValueError, "mismatch"):
                ci.verify_project(project, bundle, version, build)


class BuildTests(unittest.TestCase):
    def setUp(self):
        temp = tempfile.TemporaryDirectory()
        self.addCleanup(temp.cleanup)
        self.addCleanup(os.chdir, Path.cwd())
        os.chdir(temp.name)
        self.env = dict(GITHUB_RUN_NUMBER="45", GITHUB_RUN_ID="945", GITHUB_RUN_ATTEMPT="1",
                        CHAPTER_NUMBER="all", APP_VERSION="1.2.3", BUNDLE_IDENTIFIER="",
                        GITHUB_SHA="a" * 40, GITHUB_REF_NAME="publish", GITHUB_REPOSITORY="owner/game",
                        BUILD_NUMBER="42", REUSE_PREVIOUS="true")
        for ep in ci.EPISODES:
            for part in (1, 2):
                self.env[f"ICON_{ep}_{part}"] = f"data-{ep}-{part}"
        self.key = ci.batch_key(self.env)
        self.env["BATCH"] = self.key + "-b42"
        self.run_data = dict(id=944, run_number=44, event="workflow_dispatch", head_sha="a" * 40,
                             head_branch="publish", head_repository={"full_name": "owner/game"},
                             status="completed", conclusion="failure")
        self.outputs = {}
        for method, side_effect in [("output", self.outputs.__setitem__), ("api", None), ("artifacts", None)]:
            mock = patch.object(ci, method, side_effect=side_effect)
            setattr(self, method, mock.start())
            self.addCleanup(mock.stop)
        self.api.return_value = {"workflow_runs": [self.run_data]}
        self.artifacts.return_value = [self.asset("01")]

    def asset(self, ep, kind="IPA", build="42", **kwargs):
        name = f"Higurashi-{ep}-{self.key}-b{build}-{kind}-intermediate"
        return dict({"name": name, "expired": False, "size_in_bytes": 123}, **kwargs)

    def test_resume_seven_and_compile_only_missing_chapter(self):
        self.artifacts.return_value = ([self.asset(e, "XcodeProject") for e in ci.EPISODES] +
                                       [self.asset(e) for e in ci.EPISODES if e != "03"])
        ci.plan(self.env)
        self.assertEqual(self.outputs["build"], "42")
        rows = json.loads(self.outputs["matrix"])["include"]
        self.assertEqual(len(rows), 8)
        self.assertEqual(rows[2], dict(chapter_number="03", bundle="com.bugjump.higurashi.ep03", project="944", ipa=""))
        self.assertEqual(rows[7]["ipa"], "944")
        ci.pending(self.env)
        self.assertEqual(json.loads(self.outputs["pending"]), ["03"])
        self.artifacts.return_value.append(self.asset("03"))
        ci.pending(self.env)
        self.assertEqual(self.outputs["pending"], "[]")

    def test_reject_other_runs(self):
        for field, value in [("head_sha", "b" * 40), ("event", "pull_request"),
                             ("head_repository", {"full_name": "fork/game"}),
                             ("head_branch", "other"), ("status", "in_progress"),
                             ("conclusion", "success"), ("run_number", 46)]:
            with self.subTest(field=field):
                self.api.return_value = {"workflow_runs": [dict(self.run_data, **{field: value})]}
                self.assertEqual(ci.find_batch(self.env, self.key), ("45", {}))

    def test_changed_parameters_and_icon(self):
        for field, value in [("APP_VERSION", "1.2.4"), ("CHAPTER_NUMBER", "05"),
                             ("ICON_03_1", "changed")]:
            env = dict(self.env, **{field: value})
            self.assertEqual(ci.find_batch(env, ci.batch_key(env)), ("45", {}))
        single = dict(self.env, CHAPTER_NUMBER="08")
        self.assertEqual(ci.batch_key(single), ci.batch_key(dict(single, ICON_01_1="changed")))
        self.assertNotEqual(ci.batch_key(single), ci.batch_key(dict(single, BUNDLE_IDENTIFIER="new.app")))

    def test_bundle_override(self):
        with self.assertRaises(ValueError):
            ci.plan(dict(self.env, BUNDLE_IDENTIFIER="test.all"))
        single = dict(self.env, CHAPTER_NUMBER="07", BUNDLE_IDENTIFIER="  custom.app  ")
        ci.plan(single)
        self.assertEqual(json.loads(self.outputs["matrix"])["include"][0]["bundle"], "custom.app")
        with self.assertRaises(ValueError):
            ci.plan(dict(single, BUNDLE_IDENTIFIER="app -extraOption"))

    def test_stale_or_unmarked_artifacts(self):
        self.artifacts.return_value = [self.asset("07", expired=True), self.asset("08", size_in_bytes=0),
                                       self.asset("02", name="Higurashi-02-IPA-intermediate")]
        self.assertEqual(ci.find_batch(self.env, self.key), ("45", {}))

    def test_partial_retry_and_build_number_isolation(self):
        self.api.return_value = {"workflow_runs": [
            self.run_data, dict(self.run_data, id=943, run_number=43, conclusion="cancelled"),
            dict(self.run_data, id=941, run_number=41)]}
        self.artifacts.side_effect = {944: [self.asset("01")], 943: [self.asset("07")],
                                      941: [self.asset("08", build="41")]}.__getitem__
        self.assertEqual(ci.find_batch(self.env, self.key),
                         ("42", {"01": {"IPA": "944"}, "07": {"IPA": "943"}}))

    def test_same_run_retry(self):
        self.env["GITHUB_RUN_ATTEMPT"] = "2"
        self.assertEqual(ci.find_batch(self.env, self.key)[1]["01"]["IPA"], "945")

    def test_forced_fresh_and_api_error(self):
        ci.plan(dict(self.env, REUSE_PREVIOUS="false", CHAPTER_NUMBER="02"))
        self.api.assert_not_called()
        self.assertEqual(json.loads(self.outputs["matrix"])["include"],
                         [dict(chapter_number="02", bundle="com.bugjump.higurashi.ep02", ipa="", project="")])
        self.api.side_effect = subprocess.TimeoutExpired("gh", 30)
        ci.plan(self.env)
        self.assertEqual(self.outputs["build"], "45")

    def test_restore_ipa(self):
        def download(cmd, **kwargs):
            write_ipa(cmd[-1], "01")
        with patch.object(subprocess, "run", side_effect=download) as run:
            ci.restore(dict(self.env, CHAPTER_NUMBER="01", IPA_RUN="944", PROJECT_RUN="943"))
            self.assertEqual(run.call_count, 1)
        self.assertEqual(self.outputs["kind"], "IPA")
        self.assertEqual(len(list(Path("restored").glob("*.ipa"))), 1)

    def test_invalid_ipa_falls_back_to_project(self):
        def download(cmd, **kwargs):
            root = Path(cmd[-1])
            if cmd[3] == "944":
                write_ipa(root, "02", build="999")
            else:
                write_project(root)
        with patch.object(subprocess, "run", side_effect=download):
            ci.restore(dict(self.env, CHAPTER_NUMBER="02", IPA_RUN="944", PROJECT_RUN="943"))
        self.assertEqual(self.outputs["kind"], "XcodeProject")
        self.assertTrue(Path("build/iOS/Unity-iPhone.xcodeproj/project.pbxproj").exists())
        self.assertFalse(Path("restored").exists())

    def test_nested_restore_is_locatable_after_upload(self):
        def download(cmd, **kwargs):
            write_project(Path(cmd[-1]) / "iOS")
        with patch.object(subprocess, "run", side_effect=download):
            ci.restore(dict(self.env, CHAPTER_NUMBER="02", IPA_RUN="", PROJECT_RUN="943"))
        self.assertEqual(self.outputs["kind"], "XcodeProject")
        project = ci.locate_project(Path("build/iOS"))
        self.assertEqual(project, Path("build/iOS/iOS/Unity-iPhone.xcodeproj").resolve())

    def test_nested_metadata_mismatch_falls_back_to_unity(self):
        def download(cmd, **kwargs):
            write_project(Path(cmd[-1]) / "iOS", CFBundleVersion="41")
        with patch.object(subprocess, "run", side_effect=download):
            ci.restore(dict(self.env, CHAPTER_NUMBER="02", IPA_RUN="", PROJECT_RUN="943"))
        self.assertEqual(self.outputs["kind"], "export")
        self.assertFalse(Path("build/iOS").exists())

    def test_missing_download_or_bad_project_falls_back_to_unity(self):
        with patch.object(subprocess, "run", side_effect=[subprocess.CalledProcessError(1, "gh"), None]):
            ci.restore(dict(self.env, CHAPTER_NUMBER="01", IPA_RUN="944", PROJECT_RUN="943"))
        self.assertEqual(self.outputs["kind"], "export")
        self.assertFalse(Path("build/iOS").exists())

    def test_reject_mixed_version_bundle_and_missing_chapters(self):
        write_ipa("release", "01")
        write_ipa("release", "02", build="41")
        write_ipa("release", "03", bundle="other.app")
        write_ipa("release", "04", version="1.0.0")
        write_ipa("release", "05").write_bytes(b"truncated")
        with patch.dict(self.env, GITHUB_STEP_SUMMARY="summary"):
            ci.collect(self.env)
        self.assertEqual(self.outputs["present"], "01")
        self.assertEqual(self.outputs["missing"], "02,03,04,05,06,07,08")
        self.assertEqual(len(list(Path("verified").glob("*.ipa"))), 1)

    def test_plist_alone_does_not_count_as_an_ipa(self):
        path = Path("broken.ipa")
        with ZipFile(path, "w") as archive:
            archive.writestr("Payload/Chapter.app/Info.plist", plistlib.dumps(dict(
                CFBundleIdentifier="custom.app", CFBundleShortVersionString="1.2.3",
                CFBundleVersion="42", CFBundleExecutable="Chapter")))
        with self.assertRaises(ValueError):
            ci.verify_ipa(path, "custom.app", "1.2.3", "42")

    def test_incomplete_old_lookup_does_not_discard_newer_hits(self):
        self.api.return_value = {"workflow_runs": [
            self.run_data, dict(self.run_data, id=943, run_number=43)]}
        self.artifacts.side_effect = [[self.asset("06")], OSError("not available")]
        self.assertEqual(ci.find_batch(self.env, self.key), ("42", {"06": {"IPA": "944"}}))

    def test_full_collection(self):
        for ep in ci.EPISODES:
            write_ipa("release", ep)
        with patch.dict(self.env, GITHUB_STEP_SUMMARY="summary"):
            ci.collect(self.env)
        self.assertEqual(self.outputs["missing"], "")
        self.assertEqual(len(list(Path("verified").glob("*.ipa"))), 8)


if __name__ == "__main__":
    unittest.main(buffer=True)
