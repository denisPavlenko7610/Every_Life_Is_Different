from pathlib import Path

from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parent.parent
SOURCE = ROOT / "Assets/ThirdPartyAssets/UI/phosphor-icons/PNGs/fill"
TARGET = ROOT / "Assets/_Project/Art/UI"
ICON_SIZE = 128
ICONS = {
    "hunger": "fork-knife",
    "energy": "lightning",
    "hygiene": "bathtub",
    "social": "users",
    "fun": "game-controller",
    "sleep": "bed",
    "sofa": "couch",
    "cook": "cooking-pot",
    "basket": "basket",
    "shower": "shower",
    "toilet": "toilet",
    "hands": "hand-soap",
    "read": "book-open",
    "tv": "television-simple",
    "chat": "chat-circle-dots",
    "heart": "heart",
    "clean": "broom",
    "work": "briefcase",
    "music": "music-notes",
    "art": "paint-brush",
    "puzzle": "puzzle-piece",
    "camera": "camera",
    "phone": "phone",
    "exercise": "barbell",
    "door": "door-open",
    "walk": "person-simple-walk",
    "laptop": "laptop",
    "repair": "wrench",
    "plant": "plant",
    "light": "lightbulb",
    "clothes": "t-shirt",
    "drink": "coffee",
    "action": "hand-pointing",
    "person": "user",
    "pause": "pause",
    "home": "house",
    "zoom-in": "magnifying-glass-plus",
    "zoom-out": "magnifying-glass-minus",
    "caret": "caret-down",
    "walls": "wall",
    "build": "hammer",
    "room": "bounding-box",
    "floor": "checkerboard",
    "paint": "paint-roller",
    "window": "grid-four",
    "demolish": "trash",
    "fence": "barricade",
    "gate": "door",
    "path": "path",
    "pool": "swimming-pool",
    "tree": "tree",
    "undo": "arrow-u-up-left",
    "redo": "arrow-u-up-right",
    "copy": "eyedropper",
    "done": "check-fat",
}
RIBBON_STOPS = ((0.0, (138, 75, 224)), (0.55, (212, 72, 146)), (1.0, (236, 98, 74)))
RIBBON_SIZE = (512, 8)


def white(alpha: Image.Image) -> Image.Image:
    icon = Image.new("RGBA", alpha.size, (255, 255, 255, 0))
    icon.putalpha(alpha)
    return icon


def chevrons(count: int) -> Image.Image:
    scale = 4
    size = ICON_SIZE * scale
    alpha = Image.new("L", (size, size), 0)
    draw = ImageDraw.Draw(alpha)
    width = {1: 0.62, 2: 0.40, 3: 0.29}[count]
    height = {1: 0.72, 2: 0.60, 3: 0.52}[count]
    left = (1 - width * count) / 2 + (0.05 if count == 1 else 0)
    for index in range(count):
        x = left + index * width
        points = [(x, 0.5 - height / 2), (x + width, 0.5), (x, 0.5 + height / 2)]
        draw.polygon([(px * size, py * size) for px, py in points], fill=255)
    return white(alpha.resize((ICON_SIZE, ICON_SIZE), Image.LANCZOS))


def ribbon() -> Image.Image:
    image = Image.new("RGB", RIBBON_SIZE)
    for x in range(RIBBON_SIZE[0]):
        share = x / (RIBBON_SIZE[0] - 1)
        for (start, first), (end, second) in zip(RIBBON_STOPS, RIBBON_STOPS[1:]):
            if start <= share <= end:
                blend = (share - start) / (end - start)
                color = tuple(round(a + (b - a) * blend) for a, b in zip(first, second))
                for y in range(RIBBON_SIZE[1]):
                    image.putpixel((x, y), color)
                break
    return image


def main() -> None:
    icons = TARGET / "Icons"
    icons.mkdir(parents=True, exist_ok=True)
    for name, source in ICONS.items():
        alpha = Image.open(SOURCE / f"{source}-fill.png").convert("RGBA").getchannel("A")
        white(alpha.resize((ICON_SIZE, ICON_SIZE), Image.LANCZOS)).save(icons / f"{name}.png")
    for count in (1, 2, 3):
        chevrons(count).save(icons / f"speed-{count}.png")
    ribbon().save(TARGET / "HudRibbon.png")


if __name__ == "__main__":
    main()
