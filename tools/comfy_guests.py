"""손님 스탠딩 시안을 한 명씩 시드 여러 개로 뽑고 비교 그림을 만든다. docs/05-characters.md 손님표, 06-art.md '손님'.

사용법: python tools/comfy_guests.py <id> [시드 ...]      (시드 없으면 1001~1003)
        python tools/comfy_guests.py sheet <id>
결과: art-source/concepts/guests/<id>_<시드>.png, 비교 art-source/preview/guest_<id>_drafts.png
프롬프트는 06-art.md '공통 화풍' + 아래 캐릭터 문구. 이름·설정은 초안이라 사용자가 시안을 보고 고른다.
"""
import shutil
import subprocess
import sys
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

ROOT = Path(__file__).resolve().parent.parent
OUT = ROOT / "art-source" / "concepts" / "guests"
COMFY_OUT = Path(r"D:\Utill\ComfyUI_windows_portable\ComfyUI\output")
STYLE = ("yoneyama_mai, masterpiece, best quality, (pastel colors:1.3), (washed out:1.2), (colored lineart:1.2), pastel palette, "
         "soft colors, faded colors, light colors, high key, thin lineart, watercolor (medium), soft shading, airy, dreamy, gentle, "
         "full body, standing, front view, looking at viewer, arms at sides, simple background, white background")
LORA = "Yoneyama Mai_illustriousXL.safetensors:1.0"
ANTHRO_NEG = "human ears, human face, human hair, human nose, lips"
GUESTS = {   # id: (캐릭터 문구, 추가 제외)
    "collector": ("1boy, solo, (anthro:1.3), (furry:1.3), owl, (eurasian eagle-owl head:1.2), feather ear tufts, large orange eyes, "
                  "brown speckled feathers, beak, old gentleman, tweed vest over white shirt, bow tie, round spectacles on beak, "
                  "holding a magnifying glass, calm and wise", ANTHRO_NEG + ", wings for arms"),
    "woodworker": ("1boy, solo, (adult male:1.3), (mature man in his thirties:1.2), tall, short black hair, light stubble, "
                   "dark brown canvas work apron, grey henley shirt, rolled up sleeves, dark work pants, work boots, pencil behind ear, "
                   "kind gentle expression", "1girl, female, feminine, young, child, teenager, muscular, pink"),   # 1차는 앳된 여성처럼 나옴
    "sori": ("1girl, solo, (forest spirit:1.3), not human, (hair made of leaves and moss:1.2), green hair, (leaf-shaped ears:1.2), "
             "small glowing spores around her, (ankle-length simple white dress with long sleeves:1.3), barefoot, gentle, fantasy, "
             "(plain white background:1.4)", "shoes, nude, underwear, see-through, short dress, miniskirt, bare thighs, forest, trees, scenery"),   # 1차는 숲 배경 + 짧은 원피스
    "question": ("1other, solo, (ghost:1.3), (semi-transparent:1.2), faint pale blue glow, (blurry indistinct face:1.2), "
                 "(wearing an old-fashioned long wool coat, scarf and trousers:1.3), fully clothed, hands clasped, lonely, gentle, "
                 "floating slightly above the ground", "horror, scary, blood, skull, dark, nude, bare skin, naked, body outline"),   # 1차는 옷이 안 보여 맨몸처럼 보임
    "yeoro_f": ("1girl, solo, adult woman, (nine-tailed fox:1.2), kitsune, fox ears, nine fluffy white fox tails, long silver-white hair, "
                "golden eyes, modern cream knit cardigan, long skirt, calm mysterious smile", "child, nude, underwear, see-through, cleavage, miniskirt"),
    "yeoro_m": ("1boy, solo, adult man, (nine-tailed fox:1.2), kitsune, fox ears, nine fluffy white fox tails, silver-white hair tied back, "
                "golden eyes, modern long coat over a turtleneck, slacks, calm mysterious smile", "child, female"),
    "kkamang": ("no humans, (black cat:1.3), (nekomata:1.2), (two tails:1.3), quadruped, four legs, sitting, round yellow eyes, "
                "small red collar with a golden bell, cute, fluffy", "anthro, humanoid, 1girl, 1boy, human, standing on two legs, clothes"),
    "firstsnow": ("1other, solo, mysterious traveler in a long white hooded winter cloak, (face hidden in the shadow of the hood:1.2), "
                  "snowflakes floating around, holding a small parcel wrapped in cloth, gentle, snow spirit, androgynous",
                  "horror, scary, weapon"),
}


def gen(gid, seeds):
    OUT.mkdir(parents=True, exist_ok=True)
    who, neg = GUESTS[gid]
    for sd in seeds:
        name = f"msh_g_{gid}_{sd}"
        subprocess.run([sys.executable, "-I", str(ROOT / "tools" / "comfy_gen.py"), name, str(sd), f"{STYLE}, {who}", LORA, "--neg", neg],
                       check=True, cwd=ROOT, stdout=subprocess.DEVNULL)
        src = max(COMFY_OUT.glob(f"{name}_*.png"), key=lambda p: p.stat().st_mtime)
        shutil.copy(src, OUT / f"{gid}_{sd}.png")
        print(OUT / f"{gid}_{sd}.png")
    sheet(gid)


def sheet(gid):
    files = sorted(OUT.glob(f"{gid}_*.png"))
    try:
        f = ImageFont.truetype("malgun.ttf", 24)
    except OSError:
        f = ImageFont.load_default()
    S = Image.new("RGB", (len(files) * 320, 500), "white")
    d = ImageDraw.Draw(S)
    for i, p in enumerate(files):
        S.paste(Image.open(p).convert("RGB").resize((306, 447)), (i * 320 + 7, 0))
        d.text((i * 320 + 160, 475), f"{i + 1}안 ({p.stem.split('_')[-1]})", font=f, fill=(80, 60, 50), anchor="mm")
    out = ROOT / "art-source" / "preview" / f"guest_{gid}_drafts.png"
    S.save(out)
    print(out)


if __name__ == "__main__":
    a = sys.argv[1:]
    if a[0] == "sheet":
        sheet(a[1])
    else:
        gen(a[0], [int(s) for s in a[1:]] or [1001, 1002, 1003])
