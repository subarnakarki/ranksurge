"""How each stand-in portrait looks. The `look` lines match GameData's look text for the hunter."""

# Shared builds: broad (heavier jaw, wide shoulders), lean, and soft (rounder face, bigger eyes).
BROAD = dict(face_w=112, jaw=0.68, shoulders=262, eye_w=31, eye_h=17, eye_tilt=2, brow_w=8, soft_lash=True)
LEAN = dict(face_w=104, jaw=0.58, shoulders=238, eye_w=32, eye_h=19, eye_tilt=3, brow_w=7, soft_lash=True)
SOFT = dict(face_w=100, jaw=0.5, shoulders=214, eye_w=36, eye_h=24, eye_tilt=4, brow_w=4.5, blush=True)

PERSONAS = [
    dict(BROAD, id="toma", element="ember", glow="#FB923C", weapon="gauntlets", gauntlet="#57534E",
         skin="#7A4E35", hair="buzz", hair_c="#17120F", eye="#F59E0B", mouth="grin", stubble=True,
         coat="#EA580C", inner="#292524", collar="v", stripes=True, trim="#FDE68A", brow=2),
    dict(LEAN, id="lio", element="storm", glow="#FACC15", weapon="bow",
         skin="#F1C9A5", hair="messy", hair_c="#E8C46A", hair_hl="#FFF3C4", eye="#84CC16", mouth="calm",
         coat="#365314", inner="#D9F99D", collar="hood", head="goggles", trim="#FACC15"),
    dict(LEAN, id="jax", element="ember", glow="#F97316", weapon="staff",
         skin="#C08A62", hair="slick", hair_c="#3B2416", hair_len="short", eye="#FB923C", mouth="smirk", smudge=True,
         coat="#292524", inner="#B91C1C", collar="v", neck="goggles", trim="#F97316", brow=3),
    dict(SOFT, id="aya", element="frost", glow="#67E8F9", weapon="lance",
         skin="#F6DCC8", hair="hime", hair_c="#B9CCE0", hair_hl="#F1F7FF", hair_len="long", eye="#22D3EE", mouth="calm",
         coat="#1E3A5F", inner="#F8FAFC", collar="v", neck="fur", trim="#A5F3FC", blush=False),
    dict(SOFT, id="yuna", element="ember", glow="#F43F5E", weapon="katana",
         skin="#F3D2BE", hair="ponytail", hair_c="#141218", hair_hl="#4B4458", eye="#E11D48", mouth="stern",
         coat="#1C1917", inner="#9F1239", collar="v", head="ribbon", head_c="#DC2626", trim="#F43F5E", brow=4, eye_tilt=7, eye_h=20, blush=False),
    dict(LEAN, id="haru", element="ember", glow="#FF6B35", weapon="greatsword",
         skin="#EBC4A3", hair="spiky", hair_c="#4A1410", hair_hl="#F97316", eye="#F59E0B", mouth="smirk",
         coat="#1F2937", inner="#111827", collar="high", neck="pendant", trim="#FF6B35", brow=4, scar=True),
    dict(SOFT, id="rin", element="storm", glow="#A78BFA", weapon="daggers",
         skin="#EFD3C2", hair="swept", hair_c="#5B3E96", hair_hl="#C4B5FD", hair_len="bob", eye="#A78BFA", mouth="calm",
         coat="#18142A", inner="#18142A", collar="high", neck="mask", scarf_c="#221C38", trim="#8B5CF6", eye_tilt=8, eye_h=19, brow=3, blush=False),
    dict(SOFT, id="ines", element="frost", glow="#93C5FD", weapon="staff",
         skin="#F4D8C4", hair="bun", hair_c="#8A6A4F", hair_hl="#C7A889", eye="#60A5FA", mouth="smile",
         coat="#F1E9DA", inner="#CBD5E1", collar="v", neck="scarf", scarf_c="#3B82F6", head="glasses", trim="#93C5FD"),
    dict(LEAN, id="dex", element="storm", glow="#38BDF8", weapon="rifle",
         skin="#E7C2A0", hair="swept", hair_c="#0F1115", hair_hl="#3B4252", eye="#3F3A36", mouth="stern",
         coat="#334155", inner="#0EA5E9", collar="high", head="earpiece", trim="#38BDF8", brow=3, side_locks=False),
    dict(SOFT, id="pip", element="frost", glow="#7DD3FC", weapon="dagger",
         skin="#F7D9C2", hair="messy", hair_c="#C2622D", hair_hl="#F3A469", eye="#38BDF8", mouth="grin", freckles=True,
         coat="#0284C7", inner="#E0F2FE", collar="high", head="beanie", head_c="#7DD3FC", trim="#BAE6FD", brow_w=5.5, blush=True),
    dict(SOFT, id="eira", element="frost", glow="#BAE6FD", weapon="glaive",
         skin="#F8E4D8", hair="straight", hair_c="#EEF4FA", hair_hl="#FFFFFF", hair_len="long", eye="#7DD3FC", mouth="calm", brow_c="#B8C6D4",
         coat="#F1F5F9", inner="#BAE6FD", collar="v", neck="pendant", head="circlet", trim="#E5C07B", blush=False),
    dict(BROAD, id="teo", element="ember", glow="#FB7185", weapon="gauntlets", gauntlet="#7F1D1D",
         skin="#9A6A4A", hair="curly", hair_c="#1F1410", eye="#E11D48", mouth="smirk",
         coat="#3F3F46", inner="#78350F", collar="v", head="bandana", head_c="#BE123C", trim="#FB7185", brow=3, scar=True),
    dict(SOFT, id="suki", element="storm", glow="#C4B5FD", weapon="staff",
         skin="#F5D5C3", hair="twintails", hair_c="#B79CE8", hair_hl="#EDE4FF", hair_len="medium", eye="#8B5CF6", mouth="open",
         coat="#F5F3FF", inner="#C4B5FD", collar="v", head="headphones", head_c="#EDE9FE", pin=True, trim="#A78BFA"),
]
