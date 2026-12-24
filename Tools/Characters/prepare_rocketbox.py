import argparse
import shutil
from concurrent.futures import ProcessPoolExecutor
from pathlib import Path

from PIL import Image

COLOR_QUALITY = 93
NORMAL_SIZE = 1024
SKIPPED = ("specular", "wrinkle", " - wr")


def convert(job):
    source, target = job

    if target.exists():
        return 0

    with Image.open(source) as image:
        if target.suffix == ".jpg":
            image.convert("RGB").save(target, quality=COLOR_QUALITY, subsampling=0)
        elif "normal" in source.stem.lower():
            scale = min(1.0, NORMAL_SIZE / max(image.size))
            size = tuple(round(side * scale) for side in image.size)
            image.convert("RGB").resize(size, Image.LANCZOS).save(target, optimize=True)
        else:
            image.save(target, optimize=True)

    return 1


def is_translucent(source):
    with Image.open(source) as image:
        return image.mode == "RGBA" and image.getchannel("A").getextrema()[0] < 250


def jobs_for(avatar, target):
    for source in sorted((avatar / "Textures").glob("*.tga")):
        name = source.stem.lower()

        if any(word in name for word in SKIPPED):
            continue

        extension = ".png" if "normal" in name or is_translucent(source) else ".jpg"
        yield source, target / (source.stem + extension)


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--source", type=Path, required=True)
    parser.add_argument("--target", type=Path, required=True)
    parser.add_argument("--workers", type=int, default=6)
    arguments = parser.parse_args()
    jobs = []
    models = 0

    for model in sorted(arguments.source.glob("Assets/Avatars/*/*/Export/*_facial.fbx")):
        avatar = model.parent.parent

        if not (avatar / "Textures").is_dir():
            print("SKIPPED without textures:", avatar.name)
            continue

        target = arguments.target / avatar.parent.name / avatar.name
        target.mkdir(parents=True, exist_ok=True)
        shutil.copyfile(model, target / (avatar.name + ".fbx"))
        jobs.extend(jobs_for(avatar, target))
        models += 1

    shutil.copyfile(arguments.source / "LICENSE.md", arguments.target / "LICENSE.md")

    with ProcessPoolExecutor(arguments.workers) as pool:
        written = sum(pool.map(convert, jobs, chunksize=4))

    print("models", models, "textures", len(jobs), "written", written)


if __name__ == "__main__":
    main()
