"""Build Chapters 3, 4, and 5 story JSON files from reviewed scripts + four-language translations.

Preserves existing voice_seconds when Japanese text is unchanged.
"""
import json
import re
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]

STYLES = {
    'diary': '柔らかい若い女性の声。夜に日記を綴るような、穏やかで温かい独り言。落ち着いた自然な速さで。',
    'gentle': '柔らかい若い女性の声。指揮官に丁寧に話す。控えめで温かい、自然な会話。',
    'shy': '内気な若い女性の柔らかい声。照れて声を小さくし、少しためらいながら話す。叫ばない。',
    'uneasy': '不安そうな柔らかい若い女性の声。少し緊張してためらいながらも、丁寧に話す。',
    'surprised': '予想外の言葉に短く驚く若い女性。冒頭のえっを短く、その後は照れた小声。大声で叫ばない。',
    'startled': '突然の出来事にびくっとする若い女性。冒頭のひゃあっは一瞬高く跳ね、その後は急いで話す。',
    'happy': '安心して嬉しそうに微笑む若い女性の柔らかい声。軽やかで温かい自然な会話。',
    'affection': '内気な若い女性の柔らかい声。指揮官への深い想いを込めて、甘く優しく幸せそうに話す。叫ばない。',
    'teary': '涙ぐんで少し震える若い女性の柔らかい声。心細さと申し訳なさで小さく詰まりながら話す。',
    'battle': '内気でも大切な指揮官を守ろうとする若い女性。緊張しながらも最後まで明瞭に、決意を込めて。',
    'climax': '恐れを乗り越えて指揮官と並び立つ若い女性。澄んだ声に強い決意と希望を込めて、はっきりと。',
    'weak': '力を使い果たした若い女性の、か細く弱々しい息混じりの声。途切れがちに優しく。',
    'silent_guilt': '後ろめたさでうつむく若い女性の、小さく控えめな声。ゆっくりと静かに。',
    'oath_joy': '涙を拭いて満面の笑顔になった若い女性の澄んだ声。喜びに満ちて元気よく、でも可愛らしく。',
    'whisper': 'とても内気な若い女性が指揮官の耳元で小さく囁く声。息混じりに甘く優しく、消え入りそうに。',
}

SPEAKER_MAP = {
    '旁白': 'narrator',
    '指挥官': 'commander',
    '雅努斯': 'janus',
    '建筑师': 'architect',
}

def load_card_label(identifier):
    return {
        lang: json.loads((ROOT / f'JanusSpire2/localization/{lang}/cards.json').read_text(encoding='utf-8'))[
            f'JANUS_SPIRE2_CARD_{identifier}.title'
        ]
        for lang in ['zhs', 'eng', 'jpn', 'kor']
    }

def load_relic_label(identifier):
    return {
        lang: json.loads((ROOT / f'JanusSpire2/localization/{lang}/relics.json').read_text(encoding='utf-8'))[
            f'JANUS_SPIRE2_RELIC_{identifier}.title'
        ]
        for lang in ['zhs', 'eng', 'jpn', 'kor']
    }

def build_common_props():
    props = {}
    for name, ident in [
        ('Bandage', 'BANDAGE'),
        ('Date', 'DATE'),
        ('SmokeEmitter', 'SMOKE_EMITTER'),
        ('Opportunity', 'OPPORTUNITY'),
        ('CatCatGathering', 'CAT_CAT_GATHERING'),
        ('DawnOath', 'DAWN_OATH'),
        ('AngelPrayer', 'ANGEL_PRAYER'),
        ('AdvanceHandInHand', 'ADVANCE_HAND_IN_HAND'),
        ('AngelGlory', 'ANGEL_GLORY'),
        ('ForYourHeartOnly', 'FOR_YOUR_HEART_ONLY'),
    ]:
        props[name] = dict(texture=f'res://JanusSpire2/images/cards/{name}.png', label=load_card_label(ident), kind='card')
    for name, ident in [
        ('Voucher', 'VOUCHER'),
        ('DrinkCoupon', 'DRINK_COUPON'),
        ('BookAndPen', 'BOOK_AND_PEN'),
    ]:
        props[name] = dict(texture=f'res://JanusSpire2/images/relics/big/{name}.png', label=load_relic_label(ident), kind='prop')
    props['Diary'] = dict(
        texture='res://JanusSpire2/images/piles/Diary.png',
        label=dict(zhs='日记本', eng='Diary', jpn='日記帳', kor='일기장'),
        kind='prop',
    )
    props['TeaCup'] = dict(
        texture='res://JanusSpire2/images/story/chapter02/tea_cup.png',
        label=dict(zhs='晨雾柑橘红茶', eng='Morning Mist Tea', jpn='朝霧シトラス紅茶', kor='아침 안개 홍차'),
        kind='prop',
    )
    props['TeaSet'] = dict(
        texture='res://JanusSpire2/images/story/chapter02/tea_set.png',
        label=dict(zhs='配套茶杯', eng='Matching Cups', jpn='おそろいのカップ', kor='짝을 맞춘 찻잔'),
        kind='prop',
    )
    props['SeaGlass'] = dict(
        texture='res://JanusSpire2/images/story/chapter03/sea_glass.png',
        label=dict(zhs='碧波玻璃', eng='Sea Glass', jpn='シーグラス', kor='바다 유리'),
        kind='prop',
    )
    props['OathRing'] = dict(
        texture='res://JanusSpire2/images/story/chapter05/ringbox_open.png',
        label=dict(zhs='誓约之戒', eng='Promise Ring', jpn='誓いの指輪', kor='서약의 반지'),
        kind='prop',
    )
    return props

def parse_review_script(review_path: Path, chapter_id: str, translations: dict | None):
    raw = review_path.read_text(encoding='utf-8').splitlines()
    lines = []
    i = 0
    while i < len(raw):
        m = re.match(r'^\[(ch\d+_\d+)\]\s+(\S+)\s+·\s+([^\s（]+)(?:（([^）]+)）)?$', raw[i].strip())
        if not m:
            i += 1
            continue
        lid, sp_zh, scene, meta_str = m.groups()
        speaker = SPEAKER_MAP[sp_zh]
        meta_parts = [p.strip() for p in (meta_str or '').split('｜') if p.strip()]
        i += 1
        zh_text = ''
        jp_text = ''
        choices = []
        while i < len(raw):
            cur = raw[i]
            if not cur.strip() or cur.startswith('===') or cur.startswith('['):
                break
            if cur.startswith('日语：'):
                jp_text = cur[len('日语：'):].strip()
            elif cur.strip().startswith('回应 '):
                cm = re.match(r'^回应\s+\d+：(.+)$', cur.strip())
                if cm:
                    choices.append({'zhs': cm.group(1).strip()})
            else:
                zh_text = (zh_text + '\n' + cur.strip()).strip() if zh_text else cur.strip()
            i += 1

        entry = {
            'id': lid,
            'speaker': speaker,
            'scene': scene,
            'text': {'zhs': zh_text},
        }
        if jp_text:
            entry['text']['jpn'] = jp_text

        # Parse metadata flags
        expression = 'normal'
        style = 'gentle'
        for part in meta_parts:
            if part == '立绘隐藏':
                entry['portrait'] = False
            elif part == 'end_chapter':
                entry['end_chapter'] = True
            elif part.startswith('表情：'):
                expression = part.split('：', 1)[1].strip()
            elif part.startswith('语气：'):
                style = part.split('：', 1)[1].strip()
            elif part.startswith('特效：'):
                entry['effect'] = part.split('：', 1)[1].strip()
            elif part.startswith('道具：'):
                entry['props'] = [x.strip() for x in part.split('：', 1)[1].split(',') if x.strip()]

        if speaker == 'narrator' and 'portrait' not in entry:
            # Keep portrait visible during emotional/dialogue moments, hide on chapter end or scene openings handled per chapter
            pass

        entry['expression'] = expression
        if speaker == 'janus':
            entry['voice'] = f'{lid}.ogg'
            entry['voice_style'] = style
            entry['caption'] = STYLES.get(style, STYLES['gentle'])
            entry['voice_reference'] = 'default'
            # Strip stage direction prefix like （小声） from spoken TTS text
            tts_ja = re.sub(r'^（[^）]+）\s*', '', jp_text)
            tts_ja = re.sub(r'^『|』$', '', tts_ja)
            entry['text']['jpn'] = tts_ja

        if choices:
            entry['choices'] = choices

        # Merge translations if available
        t_lines = (translations or {}).get('lines', {})
        if lid in t_lines:
            tl = t_lines[lid]
            for lang in ('eng', 'jpn', 'kor'):
                if lang in tl and (lang != 'jpn' or speaker != 'janus'):
                    entry['text'][lang] = tl[lang]
            if choices and 'choices' in tl:
                for opt, tr_opt in zip(choices, tl['choices']):
                    opt.update(tr_opt)
        else:
            # Temporary fallback for non-Janus languages until translations json is merged
            for lang in ('eng', 'jpn', 'kor'):
                entry['text'].setdefault(lang, entry['text']['zhs'])
            for opt in choices:
                for lang in ('eng', 'jpn', 'kor'):
                    opt.setdefault(lang, opt['zhs'])

        lines.append(entry)
    return lines

def preserve_voice_seconds(output_path: Path, lines: list):
    if not output_path.exists():
        return
    old_data = json.loads(output_path.read_text(encoding='utf-8'))
    old_map = {l['id']: l for l in old_data.get('lines', [])}
    for line in lines:
        prev = old_map.get(line['id'])
        if prev and prev.get('text', {}).get('jpn') == line['text'].get('jpn') and 'voice_seconds' in prev:
            line['voice_seconds'] = prev['voice_seconds']

def default_profile():
    return dict(
        body='res://JanusSpire2/images/ui/battle_rewards/yanusi_painting.png',
        size=[1312, 1440],
        face_position=[530, 312],
        face_size=[150, 146],
        origin=[40, 30],
        scale=0.82,
        faces={n: f'res://JanusSpire2/images/story/face_{n}.png' for n in ['shy', 'worried', 'smile', 'surprised']},
    )

def changing_profile():
    art = 'res://JanusSpire2/images/story/chapter03/'
    return dict(
        body='res://JanusSpire2/images/ui/battle_rewards/yanusi_4_painting.png',
        size=[2047, 2272],
        face_position=[730, 180],
        face_size=[842, 509],
        origin=[40, 10],
        scale=0.52,
        faces={
            'normal': art + 'change_face_normal.png',
            'smile': art + 'change_face_smile.png',
            'surprised': art + 'change_face_surprised.png',
            'shy': art + 'change_face_shy.png',
            'worried': art + 'change_face_worried.png',
            'happy': art + 'change_face_happy.png',
        },
    )

def oath_profile():
    art = 'res://JanusSpire2/images/story/chapter05/'
    return dict(
        body='res://JanusSpire2/images/ui/battle_rewards/yanusi_h_painting.png',
        size=[2047, 1241],
        face_position=[948, 380],
        face_size=[137, 112],
        origin=[-60, 40],
        scale=0.88,
        faces={
            'smile': art + 'oath_face_smile.png',
            'teary': art + 'oath_face_teary.png',
            'worried': art + 'oath_face_worried.png',
            'shy': art + 'oath_face_shy.png',
            'happy': art + 'oath_face_happy.png',
            'surprised': art + 'oath_face_surprised.png',
            'startled': art + 'oath_face_startled.png',
            'oath_joy': art + 'oath_face_oath_joy.png',
        },
    )

def build_chapter03(props):
    tr_path = ROOT / 'tools/story/chapter03_translations.json'
    tr = json.loads(tr_path.read_text(encoding='utf-8')) if tr_path.exists() else None
    lines = parse_review_script(ROOT / 'docs/story/chapter03_review.txt', 'chapter03', tr)
    # Scene/portrait staging touches
    for l in lines:
        if l['id'] in ('ch03_001', 'ch03_005', 'ch03_006', 'ch03_007', 'ch03_012', 'ch03_013', 'ch03_014', 'ch03_018', 'ch03_020', 'ch03_021', 'ch03_022', 'ch03_023', 'ch03_058', 'ch03_059', 'ch03_145', 'ch03_150', 'ch03_151', 'ch03_197', 'ch03_220'):
            l['portrait'] = False
        if l['id'] == 'ch03_048':
            l['props'] = ['Bandage']
        elif l['id'] == 'ch03_062':
            l['props'] = ['TeaCup']
        elif l['id'] == 'ch03_068':
            l['props'] = ['Voucher']
        elif l['id'] == 'ch03_104':
            l['props'] = ['DrinkCoupon']
        elif l['id'] == 'ch03_113':
            l['props'] = ['Date']
        elif l['id'] == 'ch03_169':
            l['props'] = ['SeaGlass']
        elif l['id'] == 'ch03_198':
            l['props'] = ['TeaSet']
        elif l['id'] == 'ch03_207':
            l['props'] = ['Diary', 'BookAndPen']
        elif l['id'] in ('ch03_057', 'ch03_085', 'ch03_126', 'ch03_180', 'ch03_204', 'ch03_220'):
            l['props'] = []

    art3 = 'res://JanusSpire2/images/story/chapter03/'
    scenes = {
        'diary_open': dict(background=art3 + 'cabin_night.jpg', profile='default', lighten=True),
        'cabin_morning': dict(background=art3 + 'cabin_day.jpg', profile='default', lighten=False),
        'changing_oops': dict(background=art3 + 'cabin_day.jpg', profile='changing', lighten=False),
        'cabin_ribbon': dict(background=art3 + 'cabin_day.jpg', profile='changing', lighten=False),
        'market': dict(background=art3 + 'market.jpg', profile='changing', lighten=False),
        'terrace_cafe': dict(background=art3 + 'terrace.jpg', profile='changing', lighten=False),
        'high_corridor': dict(background=art3 + 'balcony.jpg', profile='changing', lighten=False),
        'gust_crisis': dict(background=art3 + 'gust.jpg', profile='changing', lighten=False),
        'sea_wind_balcony': dict(background=art3 + 'balcony.jpg', profile='changing', lighten=False),
        'cabin_tea': dict(background=art3 + 'cabin_night.jpg', profile='changing', lighten=True),
        'diary_close': dict(background=art3 + 'cabin_night.jpg', profile='default', lighten=True),
    }
    out = ROOT / 'JanusSpire2/story/chapter03.json'
    preserve_voice_seconds(out, lines)
    chapter = dict(
        id='chapter03',
        title=dict(
            zhs='第三章 · 迟到的换衣与海声之约',
            jpn='第三章・遅れたお着替えと潮騒の約束',
            eng='Chapter 3 · A Late Change and a Promise of the Sea',
            kor='제3장 · 늦어진 옷 갈아입기와 파도 소리의 약속',
        ),
        voice_root='res://JanusSpire2/audio/story/chapter03/',
        portrait_profiles={'default': default_profile(), 'changing': changing_profile()},
        scenes=scenes,
        props=props,
        lines=lines,
    )
    out.write_text(json.dumps(chapter, ensure_ascii=False, indent=2) + '\n', encoding='utf-8')
    print(f'chapter03: {len(lines)} entries, {sum("voice" in l for l in lines)} voiced')

def build_chapter04(props):
    tr_path = ROOT / 'tools/story/chapter04_translations.json'
    tr = json.loads(tr_path.read_text(encoding='utf-8')) if tr_path.exists() else None
    lines = parse_review_script(ROOT / 'docs/story/chapter04_review.txt', 'chapter04', tr)
    for l in lines:
        lid = l['id']
        if lid in ('ch04_001', 'ch04_002', 'ch04_030', 'ch04_031', 'ch04_108', 'ch04_109', 'ch04_138', 'ch04_139', 'ch04_140', 'ch04_143', 'ch04_144', 'ch04_145', 'ch04_146', 'ch04_147', 'ch04_150'):
            l['portrait'] = False
        # Opponent states (supports named opponents dict in upgraded reader)
        if lid == 'ch04_002':
            l['opponent'] = 'test_subject:idle'
        elif lid == 'ch04_009':
            l['opponent'] = 'test_subject:hurt'
        elif lid == 'ch04_011':
            l['opponent'] = 'test_subject:defeated'
        elif lid == 'ch04_031':
            l['opponent'] = 'architect:idle'
        elif lid in ('ch04_088', 'ch04_093', 'ch04_097'):
            l['opponent'] = 'architect:hurt'
        elif lid == 'ch04_117':
            l['opponent'] = 'architect:idle'
        elif lid == 'ch04_129':
            l['opponent'] = 'none'
        elif lid == 'ch04_144':
            l['opponent'] = 'architect:idle'
        elif lid == 'ch04_146':
            l['opponent'] = 'none'
        # Clear props after combat beats
        if lid in ('ch04_012', 'ch04_056', 'ch04_108', 'ch04_150'):
            l['props'] = []

    art4 = 'res://JanusSpire2/images/story/chapter04/'
    scenes = {
        'glory_boss': dict(background=art4 + 'glory_boss.jpg', profile='default', lighten=False),
        'architect_hall': dict(background=art4 + 'architect_hall.jpg', profile='default', lighten=False),
        'architect_battle_despair': dict(background=art4 + 'architect_hall.jpg', profile='default', lighten=False),
        'architect_battle_bond': dict(background=art4 + 'architect_hall.jpg', profile='default', lighten=False),
        'architect_aftermath': dict(background=art4 + 'architect_hall.jpg', profile='default', lighten=False),
        'abyss_fall': dict(background=art4 + 'abyss.jpg', profile='default', lighten=False),
        'bottom_return': dict(background='res://JanusSpire2/images/story/tower.jpg', profile='default', lighten=False),
    }
    opponents = {
        'test_subject': dict(
            texture=art4 + 'test_subject.png',
            label=dict(zhs='实验体', jpn='実験体', eng='Test Subject', kor='실험체'),
        ),
        'architect': dict(
            texture=art4 + 'architect.png',
            label=dict(zhs='建筑师', jpn='建築士', eng='The Architect', kor='건축가'),
        ),
    }
    out = ROOT / 'JanusSpire2/story/chapter04.json'
    preserve_voice_seconds(out, lines)
    chapter = dict(
        id='chapter04',
        title=dict(
            zhs='第四章 · 绝顶之前，蓝图与羁绊',
            jpn='第四章・頂の先に、設計図と絆',
            eng='Chapter 4 · Before the Summit: Blueprint and Bond',
            kor='제4장 · 정상 앞에서, 설계도와 유대',
        ),
        voice_root='res://JanusSpire2/audio/story/chapter04/',
        portrait_profiles={'default': default_profile()},
        scenes=scenes,
        props=props,
        opponents=opponents,
        lines=lines,
    )
    out.write_text(json.dumps(chapter, ensure_ascii=False, indent=2) + '\n', encoding='utf-8')
    print(f'chapter04: {len(lines)} entries, {sum("voice" in l for l in lines)} voiced')

def build_chapter05(props):
    tr_path = ROOT / 'tools/story/chapter05_translations.json'
    tr = json.loads(tr_path.read_text(encoding='utf-8')) if tr_path.exists() else None
    lines = parse_review_script(ROOT / 'docs/story/chapter05_review.txt', 'chapter05', tr)
    for l in lines:
        lid = l['id']
        if lid in ('ch05_001', 'ch05_002', 'ch05_003', 'ch05_009', 'ch05_053', 'ch05_054', 'ch05_055', 'ch05_164', 'ch05_165', 'ch05_166', 'ch05_167', 'ch05_216', 'ch05_217', 'ch05_218', 'ch05_219', 'ch05_232'):
            l['portrait'] = False
        # Opponent appearances
        if lid == 'ch05_009':
            l['opponent'] = 'architect:idle'
        elif lid == 'ch05_016':
            l['opponent'] = 'architect:hurt'
        elif lid == 'ch05_026':
            l['opponent'] = 'architect:idle'
        elif lid == 'ch05_048':
            l['opponent'] = 'none'
        elif lid == 'ch05_217':
            l['opponent'] = 'architect:idle'
        elif lid == 'ch05_220':
            l['opponent'] = 'none'
        # Azur Lane Oath Ceremony animation triggers!
        if lid == 'ch05_134':
            l['oath_stage'] = 'ringbox_closed'
        elif lid == 'ch05_138':
            l['oath_stage'] = 'ringbox_open'
        elif lid == 'ch05_144':
            l['oath_stage'] = 'clear_ringbox'
        elif lid == 'ch05_164':
            l['oath_stage'] = 'door_open'
        elif lid == 'ch05_165':
            l['oath_stage'] = 'church_feathers'
        elif lid == 'ch05_171':
            l['oath_stage'] = 'certificate_preview'
        elif lid == 'ch05_178':
            l['oath_stage'] = 'oath_prompt'
        elif lid == 'ch05_179':
            l['oath_stage'] = 'ring_wear_climax'
        elif lid == 'ch05_183':
            l['oath_stage'] = 'oath_signed'
        elif lid == 'ch05_186':
            l['expression'] = 'oath_joy'
        elif lid == 'ch05_190':
            l['oath_stage'] = 'oath_end'
        elif lid == 'ch05_203':
            l['props'] = []
        elif lid == 'ch05_216':
            l['props'] = []

    art4 = 'res://JanusSpire2/images/story/chapter04/'
    art5 = 'res://JanusSpire2/images/story/chapter05/'
    scenes = {
        'glory_door_8th': dict(background=art4 + 'glory_boss.jpg', profile='default', lighten=False),
        'architect_hall_8th': dict(background=art4 + 'architect_hall.jpg', profile='default', lighten=False),
        'abyss_fall_8th': dict(background=art4 + 'abyss.jpg', profile='default', lighten=False),
        'bottom_silence': dict(background='res://JanusSpire2/images/story/tower.jpg', profile='default', lighten=True),
        'bottom_confession': dict(background='res://JanusSpire2/images/story/tower.jpg', profile='default', lighten=True),
        'bottom_comfort': dict(background='res://JanusSpire2/images/story/tower.jpg', profile='default', lighten=True),
        'ring_reveal': dict(background='res://JanusSpire2/images/story/tower.jpg', profile='default', lighten=True),
        'oath_ceremony': dict(background=art5 + 'oath_church.jpg', profile='oath', lighten=False),
        'dawn_departure': dict(background='res://JanusSpire2/images/story/tower.jpg', profile='oath', lighten=True),
    }
    opponents = {
        'architect': dict(
            texture=art4 + 'architect.png',
            label=dict(zhs='建筑师', jpn='建築士', eng='The Architect', kor='건축가'),
        ),
    }
    out = ROOT / 'JanusSpire2/story/chapter05.json'
    preserve_voice_seconds(out, lines)
    chapter = dict(
        id='chapter05',
        title=dict(
            zhs='第五章 · 归途之前，曙色之誓',
            jpn='第五章・帰路の前に、朝焼けの誓い',
            eng='Chapter 5 · Before the Return: Dawn\'s Oath',
            kor='제5장 · 귀향 앞에서, 새벽빛의 서약',
        ),
        voice_root='res://JanusSpire2/audio/story/chapter05/',
        portrait_profiles={'default': default_profile(), 'oath': oath_profile()},
        scenes=scenes,
        props=props,
        opponents=opponents,
        lines=lines,
    )
    out.write_text(json.dumps(chapter, ensure_ascii=False, indent=2) + '\n', encoding='utf-8')
    print(f'chapter05: {len(lines)} entries, {sum("voice" in l for l in lines)} voiced')

if __name__ == '__main__':
    props = build_common_props()
    build_chapter03(props)
    build_chapter04(props)
    build_chapter05(props)
