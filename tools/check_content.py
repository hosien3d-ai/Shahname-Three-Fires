"""Check the Lite asset dependencies from a clean checkout, without Unity."""
import gzip
import json
import struct
from pathlib import Path

ASSETS = Path(__file__).resolve().parents[1] / "Assets"
DATA = ASSETS / "StreamingAssets"


def read_json(name):
    return json.loads((DATA / name).read_text(encoding="utf-8-sig"))


def check_rig(path, rig):
    with gzip.open(path, "rb") as stream:
        _, _, width, height, count = struct.unpack("<5i", stream.read(20))
        if count != rig["parts"] or min(width, height, count) < 1:
            raise ValueError(f"{path} has an invalid part count or texture size")
        for _ in range(count):
            bone, _, _, w, h, u, v = struct.unpack("<7i", stream.read(28))
            if not (0 <= bone < len(rig["bones"]) and 0 <= u < u+w <= width
                    and 0 <= v < v+h <= height):
                raise ValueError(f"{path} contains an invalid joint or texture region")
        if len(stream.read()) != width * height * 4:
            raise ValueError(f"{path} has the wrong RGBA byte count")


def main():
    for path in ASSETS.rglob("*"):
        if path.suffix != ".meta" and not Path(str(path) + ".meta").is_file():
            raise FileNotFoundError(f"Missing Unity metadata for {path}")

    data = read_json("encounters.json")
    actors, rigs = data["actors"], read_json("pieces.json")["list"]
    sheets = {s["key"]: s["cells"] for s in read_json("geometry.json")["sheets"]}
    if len(actors) != 100 or len(rigs) != len(actors) or len(data["relics"]) != 50:
        raise ValueError("Unexpected Lite roster or inventory size")
    for key, cells in sheets.items():
        with (DATA / (key + ".png")).open("rb") as image:
            header = image.read(24)
        width, height = struct.unpack(">II", header[16:24])
        for c in cells:
            if not (0 <= c["x"] < c["x"] + c["w"] <= width and
                    0 <= c["y"] < c["y"] + c["h"] <= height):
                raise ValueError(f"Out-of-bounds sprite in {key}")

    for number, (actor, rig) in enumerate(zip(actors, rigs), 1):
        if not (number == actor["number"] == rig["id"] and
                0 <= rig["cell"] < len(sheets[actor["sheet"]])):
            raise ValueError(f"Actor and rig mismatch at {number}")
        check_rig(DATA / "Pieces" / f"{number}.bytes", rig)

    designs = ["Classic", "041-A", "079-A", "079-C", "081-A"]
    designs.extend("000-" + letter for letter in "ABCDEFGHIJ")
    for design in designs:
        rig = read_json(f"Masters/{design}.json")
        if rig["design"] != design:
            raise ValueError(f"Incorrect design in {design}.json")
        check_rig(DATA / "Masters" / (design + ".bytes"), rig)

    for i in range(1, 51):
        if not (DATA / f"arm{i:02}.png").is_file():
            raise FileNotFoundError(f"Missing equipment {i}")
    with (DATA / "RegionAudio.bytes").open("rb") as bank:
        if struct.unpack("<i", bank.read(4))[0] != 24000:
            raise ValueError("Incorrect regional audio sample rate")
        for i in range(21):
            n, = struct.unpack("<i", bank.read(4))
            if not 100 <= n <= 480000 or len(bank.read(2*n)) != 2*n:
                raise ValueError(f"Invalid audio clip {i}")
        if bank.read(1):
            raise ValueError("Trailing audio data")
    print(f"OK | {len(actors)} actors | {len(designs)} designs | {len(sheets)} sheets | 50 items | 21 sounds")


if __name__ == "__main__":
    main()

