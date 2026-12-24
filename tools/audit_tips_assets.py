"""Check installed-data UI assets in the eight external ZIPs, without extracting them."""
import argparse
import hashlib
import json
from pathlib import Path
import struct
from zipfile import ZipFile

ROOT = "StreamingAssets/MobileUI/"


def require(value, message):
    if not value:
        raise ValueError(message)


def catalog(archive):
    path = "data/tips.json"
    if path not in archive.namelist():
        path = "data/StreamingAssets/Data/tips.txt"
    groups = json.loads(archive.read(path).decode("utf-8-sig"))
    if isinstance(groups, dict):
        return [item for group in groups.values() for item in group]
    return groups


def audit(path, episode, baseline):
    with ZipFile(path) as archive:
        manifest = json.loads(archive.read("manifest.json"))
        files = {item["path"]: item for item in manifest["files"]}
        require(len(files) == len(manifest["files"]), "Duplicate manifest paths")
        require(manifest["gameId"] == f"higurashi-{episode:02}", "Wrong episode")
        require(len(files) + 1 == len(archive.infolist()), "Wrong number of files")
        ui = {key[len(ROOT):] for key in files if key.startswith(ROOT)}

        if baseline:
            with ZipFile(baseline / path.name) as source:
                original = json.loads(source.read("manifest.json"))
                old = {item["path"]: item for item in original["files"]}
                require(old == {k: v for k, v in files.items() if not k.startswith(ROOT)},
                        "Non-UI manifest entries changed")
                for key in ("formatVersion", "gameId", "chapter", "sourceEngine", "modVersion"):
                    require(original[key] == manifest[key], f"Changed {key}")

        ids = {item["Id"] for item in catalog(archive)}
        titles = json.loads(archive.read("data/" + ROOT + "tips/titles.json"))["Items"]
        require(len(ids) == len(titles) and ids == {
            item["Id"] for item in titles if item["Episode"] == episode and item["Title"].strip()
        }, "Incomplete localized titles")
        prefix = "tips" if episode == 1 else "tips_"
        required = {"tips/titles.json"}
        for tip_id in ids:
            required.update(f"tips/{prefix}{tip_id:03}_{s}.png" for s in ("normal", "hover"))
        if episode == 8:
            fragments = json.loads(archive.read("data/StreamingAssets/Data/fragmentdata.txt"))
            require({item["Id"] for item in fragments} == set(range(1, 53)), "Fragment IDs")
            variants = {1, 4, 6, 8, 9, 11, 12, 14, 18, 19, 20, 22, 23, 26, 28, 29, 30, 31,
                        33, 35, 36, 37, 38, 39, 40, 43, 44, 45, 46, 47, 48, 49, 51}
            for i in range(1, 53):
                for state in ("normal", "hover"):
                    required.add(f"fragments/k_{i}_{state}.png")
                    if i in variants:
                        required.add(f"fragments/k_{i}na_{state}.png")
            for state in ("complete", "fail", "recoverable"):
                required.add(f"fragments/fragment_{state}.png")
        require(ui == required, f"Incorrect preview set: {sorted(ui ^ required)}")
        for key in ui:
            data = archive.read("data/" + ROOT + key)
            entry = files[ROOT + key]
            require(len(data) == entry["size"] and
                    hashlib.sha256(data).hexdigest() == entry["sha256"].lower(), key)
            if key.endswith(".png"):
                require(data.startswith(b"\x89PNG\r\n\x1a\n"), key)
                require(struct.unpack(">II", data[16:24]) == (239, 150), key)
        print(f"EP{episode:02}: {len(ids)} TIPS, {len(ui)} external UI files OK")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("packs", type=Path)
    parser.add_argument("--baseline", type=Path, help="Directory containing original chapter ZIPs")
    args = parser.parse_args()
    for episode in range(1, 9):
        audit(args.packs / f"Higurashi-{episode:02}-data.zip", episode, args.baseline)


if __name__ == "__main__":
    main()
