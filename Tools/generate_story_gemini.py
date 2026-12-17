"""Paint the story reel's animation frames with a Gemini image model.

Usage:
    python Tools/generate_story_gemini.py              # every scene that is missing frames
    python Tools/generate_story_gemini.py rain code    # only these scenes, repainted

Each scene of StoryReel.cs gets three frames. The first is painted from the
game's own artwork as identity references (the cover for the kitten and the
drawing style, the owner portraits for the girl). The other two are edits of
that first frame with one small change each, so that cycling the three reads
as hand-drawn animation rather than three different pictures.

Full-size results are kept in Tools/story_source (git-ignored); the game
reads the 1600 x 900 copies in Assets/Resources/Story/<scene>_<n>.jpg.

The key is GEMINI_API_KEY in the environment. Results differ on every call,
and every call is billed to that key.
"""
from pathlib import Path
import base64
import io
import json
import os
import sys
import urllib.error
import urllib.request

from PIL import Image

ROOT = Path(__file__).resolve().parents[1]
SOURCE = ROOT / "Tools/story_source"
GAME = ROOT / "Assets/Resources/Story"
MODEL = "gemini-3-pro-image"
ENDPOINT = "https://generativelanguage.googleapis.com/v1beta/models/%s:generateContent"
REFERENCES = [ROOT / "Assets/Resources/Menu/CatastropheMainMenuClean.png", ROOT / "Assets/Resources/Owner/GirlInspection.png"]

STYLE = (
    "Illustration for the story sequence of a cozy mobile game. The first input image is the game's cover "
    "art: copy its drawing style exactly (hand-drawn 2D storybook look, clean dark-brown outlines, flat warm "
    "colours with soft cel shading, rounded cute shapes) and its kitten exactly: a small tuxedo kitten, black "
    "with a white muzzle, chest, belly and paws, pink inner ears, big green eyes and a fluffy black tail. "
    "The second input image shows the girl who owns the kitten: brown bob haircut with a straight fringe, two "
    "mint-green hair clips, big round dark eyes, rosy cheeks, a yellow sweater with a small white cat face on "
    "the chest. Draw her full body in the same style when the scene includes her. "
    "Wide 16:9 picture, composed like a frame of an animated film. No text, letters, numbers, logos, speech "
    "bubbles, borders or panels anywhere. Keep every character and all the action in the upper two thirds of the picture; the "
    "bottom third is only floor or ground, because a caption box will cover it. Scene: "
)
EDIT = (
    "The input image is one frame of a hand-drawn animation. Redraw the SAME picture as the next frame: the "
    "same composition, camera, background, lighting, colours, outlines and character designs, everything in "
    "exactly the same place, pixel for pixel wherever nothing moves. Change only this: "
)

# scene: (first frame, change for frame 2, change for frame 3)
SCENES = {
    "rain": (
        "a rainy night on a quiet American suburban street, wet road shining under one warm street lamp, dark "
        "houses with a few lit windows. The girl stands in the middle under a clear umbrella, holding an open "
        "cardboard box against her chest; the tiny kitten peeks out of the box, wet and wide-eyed, looking up "
        "at her. She smiles down at it warmly. Rain streaks, soft blue night colours, warm light on the two.",
        "the kitten has closed its eyes happily and leans its head against the girl's hand; the girl's eyes are "
        "closed in a smile. A small pink heart floats above the kitten.",
        "the kitten looks straight out at the viewer with one paw raised on the edge of the box, ears perked; "
        "the girl has taken one step forward, walking home.",
    ),
    "naughty": (
        "a sunny living room in daytime. The kitten stands on a wooden table and pushes a blue mug over the "
        "edge with one paw; the mug is tipping. On the floor below lie the pieces of an already broken flower "
        "vase and a fallen laptop. Behind, the girl stands in the doorway with both hands on her cheeks, mouth "
        "open in dismay. Playful, comic mood.",
        "the blue mug is now falling in mid-air halfway to the floor with drops of coffee flying; the kitten "
        "watches it fall with an innocent face, paw still stretched out.",
        "the blue mug has smashed on the floor into pieces with a small splash; the kitten sits upright on the "
        "table looking away innocently, tail curled; the girl covers her eyes with one hand and sighs.",
    ),
    "secret": (
        "night in the same living room, lit only by moonlight from the window. Close view of the floor: among "
        "the shards of a broken porcelain vase lies a small ancient gold medallion shaped like a cat's paw "
        "print, glowing softly. The kitten crouches beside it, serious and curious, one paw reaching toward "
        "it, the golden glow reflected in its big eyes. Mysterious, magical mood, deep blue and violet shadows.",
        "the kitten's paw now touches the medallion and the glow is much brighter, with thin rays of golden "
        "light spreading across the floor and lighting the kitten's face.",
        "the glow now rises from the medallion as a shimmering golden paw-print symbol floating in the air "
        "above it, with sparkles; the kitten looks up at it in wonder, ears forward.",
    ),
    "map": (
        "an old parchment world map spread out on the wooden floor, seen from above at a slight angle, with "
        "simple hand-drawn continents. Three glowing golden paw prints mark western Europe, eastern China and "
        "Egypt, each beside a tiny drawing: a classical museum with columns, a red Chinese palace with a "
        "yellow roof, and a pyramid. A dotted red line runs from North America to Europe, on to China and "
        "back to Egypt. The kitten sits at the edge of the map studying it, a candle beside it.",
        "the kitten has put one front paw firmly on the paw print over Europe; that paw print shines brighter "
        "than the others and the candle flame leans to one side.",
        "the kitten stands on the map with its head raised and its tail straight up, determined, and all three "
        "paw prints shine brightly with small sparkles.",
    ),
    "go": (
        "early morning, golden sunrise light. The kitten stands on the windowsill of the living room at the "
        "open window, seen from behind and slightly to the side, a tiny red bandana bundle on a stick over "
        "its shoulder, looking out over rooftops toward the rising sun. In the room behind it the girl sleeps "
        "on the sofa under a blanket. Adventurous, hopeful mood.",
        "the kitten has turned its head back to look at the sleeping girl one last time, with a small fond "
        "smile; the curtain lifts a little in the breeze.",
        "the kitten is crouched low on the windowsill, hindquarters raised and tail up, about to leap out "
        "through the open window; the curtain blows outward.",
    ),
    "code": (
        "deep inside an Egyptian pyramid: a tall sandstone chamber lit by two wall torches, sand on the floor. "
        "The back wall is covered with rows of carved hieroglyphs of cats, fish, moons and paw prints. One row "
        "of seven paw-print glyphs in the middle of the wall glows gold. The kitten stands on the sand in "
        "front of the wall, seen from behind and to the side, small against the wall, looking up at the "
        "glowing row. Awe and mystery, warm gold and deep brown.",
        "the glowing row of paw-print glyphs is much brighter and beams of golden light shine out of it into "
        "the chamber; dust and sand lift into the air; the kitten's fur is ruffled by the force.",
        "the whole wall of glyphs now glows gold, a great golden paw-print symbol shines in the air in front "
        "of the wall, and the kitten stands tall facing it with its eyes shining gold.",
    ),
    "rule": (
        "a grand throne room in bright daylight with banners that carry a gold paw print. The kitten, wearing "
        "a small golden crown, sits proudly on a huge throne made of stacked cushions at the top of a few "
        "steps. At the foot of the steps the girl kneels cheerfully and holds up an open can of fish as an "
        "offering; beside her two other friendly people in simple clothes bow and hold a ball of yarn and a "
        "bowl of milk. Comic, triumphant mood.",
        "the kitten has raised one front paw in a regal wave and closed its eyes smugly; the girl lifts the "
        "can of fish higher and small pink hearts float above the three people.",
        "the kitten leans forward and sniffs toward the can of fish with its tongue out, crown slipping a "
        "little to one side; the girl laughs.",
    ),
    "home": (
        "the same rainy night street as a storybook opening: wet road, one warm street lamp, dark houses with "
        "a few lit windows. But now the cat is enormous, as tall as the houses, fluffy and gentle, wearing a "
        "small golden crown. It walks down the middle of the street carrying an open cardboard box carefully "
        "in its front paws against its chest; the tiny girl sits inside the box, smiling up at the cat and "
        "holding a clear umbrella. Tender, funny mood, soft blue night colours with warm light on the two.",
        "the giant cat has closed its eyes happily and tilted its head down toward the box; the tiny girl "
        "reaches up and pats its white chin. A small pink heart floats above them.",
        "the giant cat has taken one step forward and looks ahead down the street; the tiny girl waves at the "
        "viewer from the box.",
    ),
    "end": (
        "a cozy living room on a warm morning, sunlight through the window. The enormous fluffy tuxedo cat is "
        "curled up on the floor and fills half the room, asleep with a content smile; the girl, tiny beside "
        "it, sleeps leaning against its white belly under a small blanket. A golden crown hangs on the corner "
        "of a floor lamp, and a framed map with paw prints hangs on the wall. Peaceful, happy ending.",
        "the cat's side has risen with a deep breath and the tip of its tail is curled the other way; the "
        "girl has snuggled slightly deeper into its fur.",
        "the cat has opened one eye and looks at the viewer with a knowing wink, one ear turned; the girl "
        "smiles in her sleep.",
    ),
}


def api_key() -> str:
    key = os.environ.get("GEMINI_API_KEY", "").strip()
    if not key:
        sys.exit("Set GEMINI_API_KEY in the environment first.")
    return key


def part(image) -> dict:
    """An image part from a file path or from raw bytes."""
    if isinstance(image, Path):
        mime = "image/png" if image.suffix == ".png" else "image/jpeg"
        data = image.read_bytes()
    else:
        mime, data = "image/png", image
    return {"inlineData": {"mimeType": mime, "data": base64.b64encode(data).decode()}}


def generate(prompt: str, images: list, key: str) -> bytes:
    payload = {
        "contents": [{"role": "user", "parts": [part(image) for image in images] + [{"text": prompt}]}],
        "generationConfig": {"responseModalities": ["IMAGE"], "imageConfig": {"aspectRatio": "16:9", "imageSize": "2K"}},
    }
    request = urllib.request.Request(ENDPOINT % MODEL, data=json.dumps(payload).encode("utf-8"),
                                     headers={"Content-Type": "application/json", "x-goog-api-key": key})
    body = None
    for attempt in range(3):
        try:
            with urllib.request.urlopen(request, timeout=600) as response:
                body = json.load(response)
            break
        except urllib.error.HTTPError as error:
            text = error.read().decode("utf-8", "replace")[:1500]
            if error.code not in (429, 500, 503) or attempt == 2:
                sys.exit("Gemini API error %s: %s" % (error.code, text))
        except (urllib.error.URLError, TimeoutError):
            if attempt == 2:
                raise
    for candidate in body.get("candidates", []):
        for item in candidate.get("content", {}).get("parts", []):
            inline = item.get("inlineData") or item.get("inline_data")
            if inline and inline.get("data"):
                return base64.b64decode(inline["data"])
    sys.exit("No image in the response: " + json.dumps(body)[:1500])


def save(scene: str, index: int, data: bytes) -> bytes:
    """Keeps the full-size picture and writes the game copy; returns PNG bytes for the next edit."""
    SOURCE.mkdir(parents=True, exist_ok=True)
    GAME.mkdir(parents=True, exist_ok=True)
    picture = Image.open(io.BytesIO(data)).convert("RGB")
    picture.save(SOURCE / ("%s_%d.png" % (scene, index)))
    picture.resize((1600, 900), Image.LANCZOS).save(GAME / ("%s_%d.jpg" % (scene, index)), quality=86)
    buffer = io.BytesIO()
    picture.save(buffer, "PNG")
    return buffer.getvalue()


def main() -> None:
    asked = sys.argv[1:]
    unknown = [name for name in asked if name not in SCENES]
    if unknown:
        sys.exit("Unknown scene: %s. Scenes: %s" % (", ".join(unknown), ", ".join(SCENES)))
    key = api_key()
    for scene in asked or SCENES:
        if not asked and all((GAME / ("%s_%d.jpg" % (scene, n))).exists() for n in range(3)):
            continue
        first, second, third = SCENES[scene]
        print("Painting", scene, "frame 1 ...", flush=True)
        base = save(scene, 0, generate(STYLE + first, REFERENCES, key))
        for index, change in ((1, second), (2, third)):
            print("Painting", scene, "frame", index + 1, "...", flush=True)
            save(scene, index, generate(EDIT + change, [base], key))
    print("Done.")


if __name__ == "__main__":
    main()
