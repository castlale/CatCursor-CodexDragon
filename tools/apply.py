"""Build a separate Windows source tree using a local Cat Cursor checkout.

Requires Python 3.9+. No network requests, builds, or in-place edits.
The recipe contains insertions and half-open ranges in the original LF text.
"""
import argparse
import hashlib
import json
from pathlib import Path
import re


ROOT = Path(__file__).resolve().parent.parent
UPSTREAM = "brocketdesign/cat-cursor"
REVISION = "d85b52bf5a2cacb38d179bf348e74ae5f6b8e441"
INPUT = re.compile(r"(windows/[\w-]+\.(cs|csproj|manifest|hlsl)|Languages/[\w-]+\.json|Sounds/[\w-]+\.wav)")


def normalized(path):
    if path.suffix == ".wav":
        return path.read_bytes()
    return path.read_text(encoding="utf-8").encode("utf-8")


def digest(data):
    return hashlib.sha256(data).hexdigest()


def reconstruct(data, chunks):
    text = data.decode("utf-8")
    output = []
    for item in chunks:
        if isinstance(item, str):
            output.append(item)
        else:
            first, end = item
            if not 0 <= first < end <= len(text):
                raise ValueError("Invalid source range")
            output.append(text[first:end])
    return "".join(output).encode("utf-8")


def apply(source, destination, extension=ROOT):
    source, destination = source.resolve(), destination.resolve()
    if destination.exists():
        raise FileExistsError(f"Output already exists: {destination}")
    if destination.is_relative_to(source) or destination.is_relative_to(extension):
        raise ValueError("Choose an output directory outside the two source trees")
    recipe = json.loads((extension / "changes.json").read_text(encoding="utf-8"))
    if (recipe["upstream"], recipe["revision"]) != (UPSTREAM, REVISION):
        raise ValueError("Wrong upstream revision in changes.json")

    # Validate the complete set of build inputs before creating any output.
    files = {}
    for name, expected in recipe["inputs"].items():
        if not INPUT.fullmatch(name):
            raise ValueError(f"Unexpected input name: {name}")
        data = normalized(source / name)
        if digest(data) != expected:
            raise ValueError(f"{name} does not match {UPSTREAM} at {REVISION}")
        files[name] = data
    for name, edit in recipe["changes"].items():
        data = reconstruct(files[name], edit["chunks"])
        if digest(data) != edit["sha256"]:
            raise ValueError(f"Could not reconstruct {name}")
        files[name] = data
    for folder, pattern in (("windows", "Dragon*.cs"), ("tests", "*Tests.cs")):
        for file in sorted((extension / folder).glob(pattern)):
            name = f"{folder}/{file.name}"
            if name in files:
                raise ValueError(f"Duplicate source: {name}")
            files[name] = normalized(file)
    for name in ("windows/DragonRig.cs", "windows/DragonArt.cs", "windows/DragonMotion.cs", "windows/DragonTicket.cs", "tests/DragonTests.cs", "tests/FollowTests.cs", "tests/OverlayTests.cs"):
        if name not in files:
            raise ValueError(f"Missing extension file: {name}")

    destination.mkdir(parents=True, exist_ok=False)
    for name, data in files.items():
        path = destination / name
        path.parent.mkdir(exist_ok=True)
        with path.open("xb") as stream:
            stream.write(data)
    return len(files)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("source", type=Path, help=f"Root of {UPSTREAM} at {REVISION}")
    parser.add_argument("destination", type=Path, help="New directory for the Windows sources")
    args = parser.parse_args()
    try:
        count = apply(args.source, args.destination)
    except (OSError, ValueError, KeyError, TypeError) as error:
        parser.error(str(error))
    print(f"Prepared {count} files in {args.destination.resolve()}")
