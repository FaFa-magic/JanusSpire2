extends Control
## Pure presentation: deliberately independent of combat, networking and saves.
signal closed
signal completed
signal sfx_requested(event_path: String)

const ART = "res://JanusSpire2/images/story/"
const VOICE = "res://JanusSpire2/audio/story/chapter01/"
const CHAPTER = "res://JanusSpire2/story/chapter01.json"
const PORTRAIT = "res://JanusSpire2/images/ui/battle_rewards/yanusi_painting.png"
const DESIGN = Vector2(1920, 1080)
const LANGUAGES = ["zhs", "eng", "jpn", "kor"]
const LANGUAGE_NAMES = ["简体中文", "English", "日本語", "한국어"]
const LANGUAGE_FONTS = {
 "zhs": {
  "body": ["res://fonts/zhs/SourceHanSerifSC-Medium.otf", "res://JanusSpire2/fonts/diary/SourceHanSerifSC-Medium.otf"],
  "speaker": ["res://fonts/zhs/SourceHanSerifSC-Bold.otf", "res://fonts/zhs/SourceHanSerifSC-Medium.otf", "res://JanusSpire2/fonts/diary/SourceHanSerifSC-Medium.otf"]
 },
 "jpn": {
  "body": ["res://fonts/jpn/NotoSansCJKjp-Medium.otf"],
  "speaker": ["res://fonts/jpn/NotoSansCJKjp-Bold.otf", "res://fonts/jpn/NotoSansCJKjp-Medium.otf"]
 },
 "kor": {
  "body": ["res://fonts/kor/GyeonggiCheonnyeonBatangBold.ttf"],
  "speaker": ["res://fonts/kor/GyeonggiCheonnyeonBatangBold.ttf"]
 },
 "eng": {
  "body": ["res://fonts/kreon_regular.ttf", "res://JanusSpire2/fonts/kreon_bold.ttf"],
  "speaker": ["res://fonts/kreon_bold.ttf", "res://JanusSpire2/fonts/kreon_bold.ttf"]
 }
}
const COPY = {
 "zhs": {"hide":"隐藏", "auto":"自动", "history":"历史", "mute":"静音", "exit":"退出", "skip":"快进", "next":"点击继续 / Space", "narrator":"", "janus":"雅努斯", "commander":"指挥官", "architect":"建筑师", "back":"返回剧情", "replay":"重听", "history_title":"对话回顾", "exit_title":"退出剧情？", "exit_hint":"本章可随时从时间线重新阅读。", "cancel":"继续阅读", "return":"返回章节", "choice":"请选择你的回应", "wear_ring":"按住戒指向上拖动，为雅努斯戴上誓约之戒（或按 Space）", "wear_ring_short":"向上拖动戴上戒指"},
 "eng": {"hide":"Hide", "auto":"Auto", "history":"History", "mute":"Mute", "exit":"Exit", "skip":"Skip", "next":"Click / Space to continue", "narrator":"", "janus":"Janus", "commander":"Commander", "architect":"The Architect", "back":"Back to Story", "replay":"Replay", "history_title":"Dialogue History", "exit_title":"Leave the story?", "exit_hint":"You can read this chapter again from the timeline.", "cancel":"Keep Reading", "return":"Back to Chapter", "choice":"Choose your reply", "wear_ring":"Hold and drag the ring upward onto Janus's finger (or press Space)", "wear_ring_short":"Drag ring onto finger"},
 "jpn": {"hide":"非表示", "auto":"自動", "history":"履歴", "mute":"消音", "exit":"終了", "skip":"早送り", "next":"クリック / Space で次へ", "narrator":"", "janus":"ジェーナス", "commander":"指揮官", "architect":"建築士", "back":"物語へ戻る", "replay":"再生", "history_title":"会話履歴", "exit_title":"物語を終了しますか？", "exit_hint":"この章はタイムラインから何度でも読めます。", "cancel":"読み続ける", "return":"章の詳細へ", "choice":"返事を選んでください", "wear_ring":"指輪を押したまま上にドラッグして、ジェーナスの指にはめてください（または Space）", "wear_ring_short":"指輪を上にドラッグ"},
 "kor": {"hide":"숨기기", "auto":"자동", "history":"기록", "mute":"음소거", "exit":"나가기", "skip":"빨리 감기", "next":"클릭 / Space로 계속", "narrator":"", "janus":"제너스", "commander":"지휘관", "architect":"건축가", "back":"스토리로 돌아가기", "replay":"다시 듣기", "history_title":"대화 기록", "exit_title":"스토리를 나갈까요?", "exit_hint":"타임라인에서 언제든 다시 읽을 수 있습니다.", "cancel":"계속 읽기", "return":"챕터로 돌아가기", "choice":"대답을 선택해 주세요", "wear_ring":"반지를 누른 채 위로 드래그해 제너스의 손가락에 끼워 주세요 (또는 Space)", "wear_ring_short":"반지를 위로 드래그"}
}
const OATH_ART = "res://JanusSpire2/images/story/chapter05/"
const OATH_AUDIO = "res://JanusSpire2/audio/story/chapter05/"
const OATH_VIDEO = "res://JanusSpire2/videos/story/chapter05/oath_cg.ogv"
const OATH_HAND_RECT = Rect2(852, -40, 460, 692)
const OATH_RING_SIZE = Vector2(116, 68)
const OATH_RING_START_CENTER = Vector2(960, 622)
const OATH_RING_TARGET_CENTER = Vector2(960, 358)
const JANUS_SPINE_DATA = "res://JanusSpire2/animations/characters/Janus/yanusi_spine.tres"
const ARCHITECT_SPINE_DATA = "res://animations/monsters/architect/architect_skel_data.tres"
const ARCHITECT_ATTACK_SFX = "event:/sfx/enemy/enemy_attacks/architect/architect_ending_attack"
const ARCHITECT_RED = Color(1.0, 0.30, 0.30)
const ARCHITECT_RED_HEX = "#ff4a4a"

var _chapter: Dictionary = {}
var _chapter_id = "chapter01"
var _voice_root = VOICE
var _scene_key = ""
var _profile: Dictionary = {}
var _prop_keys: Array = []
var _prop_layout: String = "auto"
var _prop_rect: Array = []
var _visual_time = 0.0
var _sway_time = 0.0
var _cuddled = false
var _lines: Array = []
var _index = -1
var _language = "zhs"
var _font: Font
var _speaker_font: Font
var _history: Array[Dictionary] = []
var _auto = false
var _skip = false
var _muted = false
var _hidden = false
var _choosing = false
var _finished = false
var _closing = false
var _elapsed = 0.0
var _typed = 0.0
var _transition = 0.0
var _history_open = false
var _confirm_open = false
var _portrait_origin = Vector2(408, 46)
var _shake: Tween
var _fade: Tween
var _design: Control
var _background: TextureRect
var _portrait: Control
var _body: TextureRect
var _face: TextureRect
var _dialogue: Control
var _name: Label
var _speaker_panel: Panel
var _speaker_accent: ColorRect
var _text: RichTextLabel
var _hint: Label
var _title: Label
var _toolbar: HBoxContainer
var _buttons: Dictionary = {}
var _language_selector: OptionButton
var _choices: VBoxContainer
var _history_panel: Control
var _history_rows: VBoxContainer
var _scroll: ScrollContainer
var _confirm: Control
var _flash: ColorRect
var _voice: AudioStreamPlayer
var _replay: AudioStreamPlayer
var _opponent: TextureRect
var _opponent_name: Label
var _opponent_tween: Tween
var _opponent_base_pos: Vector2 = Vector2(1210, 122)
var _opponent_hover: bool = false
var _active_opponent_data: Dictionary = {}
var _props_layer: Control
var _duel_layer: Control
var _duel_janus_root: Node2D
var _duel_janus_spine: Node2D
var _duel_janus_fallback: TextureRect
var _duel_architect_root: Node2D
var _duel_architect_spine: Node2D
var _duel_architect_fallback: TextureRect
var _duel_active: bool = false
var _duel_tween: Tween
var _vfx_layer: Control
var _vfx_glow_tex: GradientTexture2D
var _stage_shake_time: float = 0.0
var _stage_shake_duration: float = 0.0
var _stage_shake_strength: float = 0.0
var _design_base_pos: Vector2 = Vector2.ZERO
var _curtain: ColorRect
var _fire_glow: TextureRect
var _background_material: ShaderMaterial
var _oath_back: Control
var _oath_rays: TextureRect
var _oath_veil: TextureRect
var _oath_front: Control
var _oath_feathers_root: Control
var _oath_feathers: Array[Dictionary] = []
var _oath_feathers_active = false
var _oath_door_light: TextureRect
var _oath_ringbox: TextureRect
var _oath_wear_backdrop: ColorRect
var _oath_hand: TextureRect
var _oath_ring_glow: TextureRect
var _oath_ring: TextureRect
var _oath_burst: TextureRect
var _oath_drag_guide: Control
var _oath_drag_hint: Label
var _oath_drag_arrows: Array[Label] = []
var _oath_wear_active: bool = false
var _oath_wear_completing: bool = false
var _oath_ring_dragging: bool = false
var _oath_ring_drag_offset: Vector2 = Vector2.ZERO
var _oath_tween: Tween
var _oath_bgm: AudioStreamPlayer
var _oath_bgm_active = false
var _oath_sfx: AudioStreamPlayer
var _oath_bell: AudioStreamPlayer
var _cg_layer: Control
var _cg_backdrop: ColorRect
var _cg_clip: Control
var _cg_video: VideoStreamPlayer
var _cg_frame_border: Panel
var _cg_hint: Label
var _cg_active: bool = false
var _cg_fading_out: bool = false
var _cg_expanded: bool = false
var _cg_time: float = 0.0
var _cg_auto_duration: float = 20.0
var _cg_tween: Tween

func _ready() -> void:
 set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
 mouse_filter = Control.MOUSE_FILTER_STOP
 process_mode = Node.PROCESS_MODE_ALWAYS
 gui_input.connect(_on_surface_input)
 resized.connect(_layout)
 _build()
 _layout()
 # Also usable in a standalone preview/test project without a game DLL.
 configure("zhs")

func configure(language: String, chapter_id: String = "chapter01") -> void:
 _language = language if COPY.has(language) else "zhs"
 _chapter_id = chapter_id if chapter_id in ["chapter01","chapter02","chapter03","chapter04","chapter05"] else "chapter01"
 _scene_key = ""
 _profile = {}
 _prop_keys = []
 _prop_layout = "auto"
 _prop_rect = []
 _active_opponent_data = {}
 _opponent_hover = false
 _opponent_base_pos = Vector2(1210, 122)
 _cuddled = false
 _clear_duel()
 _clear_vfx()
 _reset_oath_visuals()
 _opponent.hide()
 _opponent_name.hide()
 _props_layer.hide()
 _curtain.hide()
 _fire_glow.hide()
 _background_material.set_shader_parameter("lighten",false)
 _portrait.rotation = 0
 _portrait_origin = Vector2(408,46)
 _portrait.scale = Vector2(.90,.90)
 _body.texture = load(PORTRAIT)
 _body.size = Vector2(1312,1440)
 _face.position = Vector2(530,312)
 _face.size = Vector2(150,146)
 _refresh_fonts()
 var chapter_path = "res://JanusSpire2/story/"+_chapter_id+".json"
 var parsed = JSON.parse_string(FileAccess.get_file_as_string(chapter_path))
 if not parsed is Dictionary or not parsed.get("lines") is Array or parsed.lines.is_empty():
  push_error("[JanusStory] Invalid or missing chapter: " + chapter_path)
  close_reader()
  return
 _chapter = parsed
 _voice_root = str(_chapter.get("voice_root",VOICE))
 _lines = _chapter.lines
 _title.text = _localized(_chapter.title)
 _history.clear()
 _finished = false
 _show_line(0)
 _refresh_buttons()

func _load_first_font(paths: Array) -> Font:
 for path in paths:
  if ResourceLoader.exists(str(path)):
   var loaded = load(str(path))
   if loaded is Font: return loaded
 return null

func _build_multilingual_font(primary: Font) -> Font:
 if primary == null: return null
 var variation = FontVariation.new()
 variation.base_font = primary
 var fallbacks: Array[Font] = []
 for lang in ["zhs", "jpn", "kor"]:
  var candidate = _load_first_font(LANGUAGE_FONTS[lang]["body"])
  if candidate != null and candidate != primary and not fallbacks.has(candidate):
   fallbacks.append(candidate)
 if not fallbacks.is_empty():
  variation.fallbacks = fallbacks
 return variation

func _refresh_fonts() -> void:
 var spec: Dictionary = LANGUAGE_FONTS.get(_language, LANGUAGE_FONTS["zhs"])
 var body_base = _load_first_font(spec["body"])
 var speaker_base = _load_first_font(spec["speaker"])
 if body_base == null: body_base = _load_first_font(LANGUAGE_FONTS["zhs"]["body"])
 if speaker_base == null: speaker_base = body_base
 _font = _build_multilingual_font(body_base) if _language == "eng" else body_base
 _speaker_font = _build_multilingual_font(speaker_base) if _language == "eng" else speaker_base
 if _font != null: _apply_font(self)
 if _speaker_font != null:
  _name.add_theme_font_override("font", _speaker_font)
  var history_title = _history_panel.get_node_or_null("Title")
  if history_title is Control: history_title.add_theme_font_override("font", _speaker_font)
 var selector_font = _build_multilingual_font(body_base)
 if selector_font != null:
  _language_selector.add_theme_font_override("font", selector_font)
  var popup_theme = Theme.new()
  popup_theme.set_font("font", "PopupMenu", selector_font)
  popup_theme.set_font_size("font_size", "PopupMenu", 24)
  _language_selector.get_popup().theme = popup_theme

func _apply_font(node: Node) -> void:
 if node is Control:
  var bold = _speaker_font if _speaker_font != null else _font
  node.add_theme_font_override("font", _font)
  node.add_theme_font_override("normal_font", _font)
  node.add_theme_font_override("italics_font", _font)
  node.add_theme_font_override("bold_font", bold)
  node.add_theme_font_override("bold_italics_font", bold)
 for child in node.get_children(): _apply_font(child)

func _copy(key: String) -> String:
 return str(COPY[_language].get(key, key))

func _localized(value: Variant) -> String:
 if value is Dictionary: return str(value.get(_language, value.get("zhs", "")))
 return str(value)

func _control(parent: Node, rect: Rect2) -> Control:
 var node = Control.new()
 node.position = rect.position
 node.size = rect.size
 node.mouse_filter = Control.MOUSE_FILTER_IGNORE
 parent.add_child(node)
 return node

func _texture(parent: Node, path: String, rect: Rect2) -> TextureRect:
 var node = TextureRect.new()
 node.position = rect.position
 node.size = rect.size
 node.expand_mode = TextureRect.EXPAND_IGNORE_SIZE
 node.mouse_filter = Control.MOUSE_FILTER_IGNORE
 if not path.is_empty(): node.texture = load(path)
 parent.add_child(node)
 return node

func _label(parent: Node, value: String, rect: Rect2, font_size: int = 28) -> Label:
 var node = Label.new()
 node.text = value
 node.position = rect.position
 node.size = rect.size
 node.mouse_filter = Control.MOUSE_FILTER_IGNORE
 node.add_theme_font_size_override("font_size", font_size)
 node.add_theme_color_override("font_color", Color.WHITE)
 node.add_theme_color_override("font_shadow_color", Color(0.01, .03, .07, .8))
 node.add_theme_constant_override("shadow_offset_x", 1)
 node.add_theme_constant_override("shadow_offset_y", 2)
 parent.add_child(node)
 return node

func _style(color: Color, border: Color = Color.TRANSPARENT) -> StyleBoxFlat:
 var box = StyleBoxFlat.new()
 box.bg_color = color
 box.border_color = border
 box.set_border_width_all(1)
 box.set_corner_radius_all(3)
 box.content_margin_left = 16
 box.content_margin_right = 16
 return box

func _button(parent: Node, value: String, action: Callable, minimum: Vector2 = Vector2(128, 50)) -> Button:
 var node = Button.new()
 node.text = value
 node.custom_minimum_size = minimum
 node.add_theme_font_size_override("font_size", 25)
 if _font != null: node.add_theme_font_override("font", _font)
 node.add_theme_color_override("font_color", Color.WHITE)
 node.add_theme_stylebox_override("normal", _style(Color(.035,.08,.14,.8), Color(.65,.86,.96,.45)))
 node.add_theme_stylebox_override("hover", _style(Color(.10,.35,.51,.95), Color(.72,.94,1)))
 node.add_theme_stylebox_override("pressed", _style(Color(.12,.48,.65,.98), Color.WHITE))
 node.add_theme_stylebox_override("focus", _style(Color(.08,.2,.32,.4), Color.WHITE))
 parent.add_child(node)
 node.pressed.connect(action)
 return node

func _build() -> void:
 var black = ColorRect.new()
 black.color = Color.BLACK
 black.mouse_filter = Control.MOUSE_FILTER_IGNORE
 black.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
 add_child(black)
 _design = _control(self, Rect2(Vector2.ZERO, DESIGN))
 _design.clip_contents = true
 _background = _texture(_design, "", Rect2(Vector2.ZERO, DESIGN))
 _background.stretch_mode = TextureRect.STRETCH_KEEP_ASPECT_COVERED
 var lighting = Shader.new()
 lighting.code = "shader_type canvas_item; uniform bool lighten=false; varying vec4 tint; void vertex(){tint=COLOR;} void fragment(){vec4 c=texture(TEXTURE,UV); if(lighten){c.rgb=pow(c.rgb,vec3(0.55))*vec3(1.08,0.99,0.89);} COLOR=c*tint;}"
 _background_material = ShaderMaterial.new()
 _background_material.shader = lighting
 _background.material = _background_material
 var gradient = Gradient.new()
 gradient.colors = PackedColorArray([Color(1,.52,.18,.28),Color(1,.34,.1,0)])
 var glow = GradientTexture2D.new()
 glow.gradient = gradient
 glow.fill = GradientTexture2D.FILL_RADIAL
 glow.fill_from = Vector2(.5,.5)
 glow.fill_to = Vector2(1,.5)
 glow.width = 512
 glow.height = 256
 _fire_glow = _texture(_design,"",Rect2(620,460,660,440))
 _fire_glow.texture = glow
 var additive = CanvasItemMaterial.new()
 additive.blend_mode = CanvasItemMaterial.BLEND_MODE_ADD
 _fire_glow.material = additive
 _fire_glow.pivot_offset = _fire_glow.size*.5
 _fire_glow.hide()
 _build_oath_back()
 _opponent = _texture(_design,"",Rect2(1210,122,580,550))
 _opponent.stretch_mode = TextureRect.STRETCH_KEEP_ASPECT_CENTERED
 _opponent.hide()
 _opponent_name = _label(_design,"",Rect2(1210,88,580,38),28)
 _opponent_name.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
 _opponent_name.add_theme_constant_override("outline_size", 4)
 _opponent_name.add_theme_color_override("font_outline_color", Color(0.02, 0.03, 0.05, 0.92))
 _opponent_name.hide()
 _portrait = _control(_design, Rect2(_portrait_origin, Vector2(1312,1440)))
 _portrait.scale = Vector2(.90,.90)
 _body = _texture(_portrait, PORTRAIT, Rect2(0,0,1312,1440))
 _face = _texture(_portrait, "", Rect2(530,312,150,146))
 _props_layer = _control(_design, Rect2(Vector2.ZERO, DESIGN))
 _props_layer.hide()
 _build_duel_and_vfx()
 _curtain = ColorRect.new()
 _curtain.size = DESIGN
 _curtain.color = Color(.008,.015,.025,.97)
 _curtain.mouse_filter = Control.MOUSE_FILTER_IGNORE
 _design.add_child(_curtain)
 _curtain.hide()
 _build_oath_front()
 _flash = ColorRect.new()
 _flash.color = Color(1,1,1,0)
 _flash.mouse_filter = Control.MOUSE_FILTER_IGNORE
 _flash.size = DESIGN
 _design.add_child(_flash)
 _dialogue = _control(_design, Rect2(0,740,1920,340))
 # Keep the Azur Lane dialogue gradient; use a high-contrast diary nameplate.
 _texture(_dialogue, ART+"dialogue_bg.png", Rect2(0,-45,1920,385))
 _speaker_panel = Panel.new()
 _speaker_panel.position = Vector2(148,8)
 _speaker_panel.size = Vector2(360,70)
 _speaker_panel.mouse_filter = Control.MOUSE_FILTER_IGNORE
 _speaker_panel.add_theme_stylebox_override("panel",_style(Color(.025,.07,.115,.97),Color(.57,.79,.91,.85)))
 _dialogue.add_child(_speaker_panel)
 _speaker_accent = ColorRect.new()
 _speaker_accent.position = Vector2(0,0)
 _speaker_accent.size = Vector2(5,70)
 _speaker_accent.color = Color(.72,.88,.97)
 _speaker_accent.mouse_filter = Control.MOUSE_FILTER_IGNORE
 _speaker_panel.add_child(_speaker_accent)
 _name = _label(_speaker_panel,"",Rect2(26,6,318,58),36)
 _name.vertical_alignment = VERTICAL_ALIGNMENT_CENTER
 _name.add_theme_color_override("font_color",Color(.97,.985,1))
 _name.add_theme_color_override("font_shadow_color",Color.TRANSPARENT)
 _text = RichTextLabel.new()
 _text.position = Vector2(148,100)
 _text.size = Vector2(1624,196)
 _text.mouse_filter = Control.MOUSE_FILTER_IGNORE
 _text.bbcode_enabled = true
 _text.scroll_active = false
 _text.add_theme_font_size_override("normal_font_size",32)
 _text.add_theme_font_size_override("bold_font_size",32)
 _text.add_theme_font_size_override("italics_font_size",32)
 _text.add_theme_font_size_override("bold_italics_font_size",32)
 _text.add_theme_constant_override("line_separation",8)
 _text.add_theme_color_override("default_color",Color.WHITE)
 _text.add_theme_color_override("font_shadow_color",Color(.01,.02,.04,.95))
 _text.add_theme_constant_override("shadow_offset_x",1)
 _text.add_theme_constant_override("shadow_offset_y",2)
 _text.add_theme_constant_override("outline_size",2)
 _text.add_theme_color_override("font_outline_color",Color(.01,.02,.04,.8))
 _dialogue.add_child(_text)
 _hint = _label(_dialogue,"",Rect2(1280,300,490,32),21)
 _hint.horizontal_alignment = HORIZONTAL_ALIGNMENT_RIGHT
 _texture(_dialogue,ART+"next.png",Rect2(1800,307,26,20))
 _build_cg_layer()
 _title = _label(_design,"",Rect2(38,26,710,45),24)
 _toolbar = HBoxContainer.new()
 _toolbar.position = Vector2(900,24)
 _toolbar.add_theme_constant_override("separation",8)
 _design.add_child(_toolbar)
 _buttons.hide = _button(_toolbar,"",_toggle_hidden)
 _buttons.auto = _button(_toolbar,"",_toggle_auto)
 _buttons.history = _button(_toolbar,"",_open_history)
 _buttons.mute = _button(_toolbar,"",_toggle_mute)
 _buttons.skip = _button(_toolbar,"",_toggle_skip)
 _buttons.exit = _button(_toolbar,"",_ask_exit)
 _language_selector = OptionButton.new()
 _language_selector.custom_minimum_size = Vector2(168,50)
 _language_selector.add_theme_font_size_override("font_size",24)
 _language_selector.add_theme_stylebox_override("normal",_style(Color(.035,.08,.14,.9),Color(.65,.86,.96,.6)))
 _language_selector.add_theme_stylebox_override("hover",_style(Color(.10,.35,.51,.95),Color(.72,.94,1)))
 for language_name in LANGUAGE_NAMES: _language_selector.add_item(language_name)
 _language_selector.item_selected.connect(func(index: int): _set_language(LANGUAGES[index]))
 _toolbar.add_child(_language_selector)
 _toolbar.minimum_size_changed.connect(func():call_deferred("_position_toolbar"))
 _choices = VBoxContainer.new()
 _choices.position = Vector2(460,460)
 _choices.size = Vector2(1000,240)
 _choices.add_theme_constant_override("separation",20)
 _design.add_child(_choices)
 _history_panel = _modal()
 _history_panel.name = "History"
 _texture(_history_panel,ART+"chat_bg.png",Rect2(120,100,1680,120))
 var history_title = _label(_history_panel,"HISTORY",Rect2(168,125,1200,60),36)
 history_title.name = "Title"
 history_title.add_theme_color_override("font_color",Color(.12,.22,.30))
 history_title.add_theme_color_override("font_shadow_color",Color.TRANSPARENT)
 var back = _button(_history_panel,"",_close_history,Vector2(260,58))
 back.name = "Back"
 back.position = Vector2(1480,131)
 _scroll = ScrollContainer.new()
 _scroll.position = Vector2(156,241)
 _scroll.size = Vector2(1608,720)
 _scroll.horizontal_scroll_mode = ScrollContainer.SCROLL_MODE_DISABLED
 _history_panel.add_child(_scroll)
 _history_rows = VBoxContainer.new()
 _history_rows.size_flags_horizontal = Control.SIZE_EXPAND_FILL
 _history_rows.add_theme_constant_override("separation",16)
 _scroll.add_child(_history_rows)
 _confirm = _modal()
 _label(_confirm,"",Rect2(420,370,1100,90),46).name = "Title"
 _label(_confirm,"",Rect2(420,475,1100,80),30).name = "Hint"
 var cancel = _button(_confirm,"",_cancel_exit,Vector2(420,70))
 cancel.name = "Cancel"
 cancel.position = Vector2(420,620)
 var leave = _button(_confirm,"",close_reader,Vector2(420,70))
 leave.name = "Leave"
 leave.position = Vector2(1020,620)
 _voice = AudioStreamPlayer.new()
 _voice.name = "ChapterVoice"
 if AudioServer.get_bus_index("SFX")>=0: _voice.bus = "SFX"
 add_child(_voice)
 _replay = AudioStreamPlayer.new()
 _replay.name = "HistoryVoice"
 if AudioServer.get_bus_index("SFX")>=0: _replay.bus = "SFX"
 add_child(_replay)
 _oath_bgm = AudioStreamPlayer.new()
 _oath_bgm.name = "OathBgm"
 if AudioServer.get_bus_index("SFX")>=0: _oath_bgm.bus = "SFX"
 _oath_bgm.finished.connect(func():
  if _oath_bgm_active and not _closing: _oath_bgm.play()
 )
 add_child(_oath_bgm)
 _oath_sfx = AudioStreamPlayer.new()
 _oath_sfx.name = "OathSfx"
 if AudioServer.get_bus_index("SFX")>=0: _oath_sfx.bus = "SFX"
 add_child(_oath_sfx)
 _oath_bell = AudioStreamPlayer.new()
 _oath_bell.name = "OathBell"
 if AudioServer.get_bus_index("SFX")>=0: _oath_bell.bus = "SFX"
 add_child(_oath_bell)

func _modal() -> Control:
 var node = _control(_design,Rect2(Vector2.ZERO,DESIGN))
 node.mouse_filter = Control.MOUSE_FILTER_STOP
 var shade = ColorRect.new()
 shade.color = Color(.015,.035,.065,.95)
 shade.size = DESIGN
 shade.mouse_filter = Control.MOUSE_FILTER_IGNORE
 node.add_child(shade)
 node.hide()
 return node

func _layout() -> void:
 if _design == null: return
 var factor = minf(size.x / DESIGN.x,size.y / DESIGN.y)
 _design.scale = Vector2.ONE * factor
 _design_base_pos = (size - DESIGN * factor) * .5
 _design.position = _design_base_pos

func _position_toolbar() -> void:
 if _toolbar == null: return
 _toolbar.reset_size()
 _toolbar.position = Vector2(DESIGN.x-32-_toolbar.size.x,24)
 _title.size.x = minf(710,_toolbar.position.x-76)

func _refresh_buttons() -> void:
 for key in ["hide","auto","history","mute","skip","exit"]:
  var active = (key=="auto" and _auto) or (key=="skip" and _skip) or (key=="mute" and _muted) or (key=="hide" and _hidden)
  _buttons[key].text = ("✓ " if active else "")+_copy(key)
 _hint.text = _copy("wear_ring_short") if _oath_wear_active else (_copy("choice") if _choosing else _copy("next"))
 if _oath_drag_hint != null: _oath_drag_hint.text = _copy("wear_ring")
 if _cg_hint != null: _cg_hint.text = _copy("next")
 _history_panel.get_node("Title").text = _copy("history_title")
 _history_panel.get_node("Back").text = _copy("back")
 _confirm.get_node("Title").text = _copy("exit_title")
 _confirm.get_node("Hint").text = _copy("exit_hint")
 _confirm.get_node("Cancel").text = _copy("cancel")
 _confirm.get_node("Leave").text = _copy("return")
 _language_selector.select(LANGUAGES.find(_language))
 call_deferred("_position_toolbar")

func _show_line(index: int) -> void:
 if _closing: return
 _voice.stop()
 _voice.stream_paused = false
 _replay.stop()
 if index >= _lines.size():
  _complete_chapter()
  return
 _index = index
 var line: Dictionary = _lines[index]
 if _cg_active and not _cg_fading_out and not line.has("cg_video"):
  _stop_oath_cg()
 if line.has("cg_video"):
  _choosing = false
  _choices.hide()
  _skip = false
  _elapsed = 0
  _typed = 0
  _start_oath_cg(str(line.cg_video), float(line.get("cg_duration", 20.0)))
  _refresh_buttons()
  return
 if not bool(line.get("keep_duel", false)): _clear_vfx()
 if line.has("scene"): _set_scene(str(line.scene))
 _elapsed = 0
 _typed = 0
 _text.text = _format_story_bbcode(_localized(line.text))
 _text.visible_characters = 0
 _name.text = _copy(line.speaker)
 var is_architect_speaker: bool = str(line.speaker) == "architect"
 _name.add_theme_color_override("font_color", ARCHITECT_RED if is_architect_speaker else Color(.97,.985,1))
 if _speaker_accent != null:
  _speaker_accent.color = Color(.96,.28,.28) if is_architect_speaker else Color(.72,.88,.97)
 _speaker_panel.visible = line.speaker != "narrator"
 _portrait.visible = line.get("portrait",true)
 _portrait.modulate = Color.WHITE if line.speaker == "janus" else Color(.82,.86,.90)
 var expression: String = "sleep" if _scene_key=="sleep" else line.get("expression","normal")
 _face.visible = expression != "normal"
 if _face.visible:
  var faces: Dictionary = _profile.get("faces",{})
  var face_path = str(faces.get(expression,ART+"face_"+expression+".png"))
  _face.visible = ResourceLoader.exists(face_path)
  if _face.visible: _face.texture = load(face_path)
 if line.has("background"):
  _background.texture = load(ART+str(line.background)+".jpg")
  _transition = .42
  _background.modulate.a = .1
 if _shake != null: _shake.kill()
 _portrait.position = _portrait_origin
 _portrait.rotation_degrees = -7 if _cuddled else 0
 if _cuddled: _portrait.position += Vector2(80,135)
 if line.has("opponent"): _set_opponent(str(line.opponent))
 if line.has("oath_stage"): _apply_oath_stage(str(line.oath_stage))
 if line.has("duel_stage"):
  _apply_duel_stage(str(line.duel_stage))
 elif _duel_active and not bool(line.get("keep_duel", false)):
  _clear_duel()
 if _duel_active:
  _portrait.visible = false
  _opponent.visible = false
  _opponent_name.visible = false
 if line.has("props"):
  _prop_keys = line.props.duplicate()
  _prop_layout = str(line.get("prop_layout", "auto"))
  _prop_rect = line.get("prop_rect", []).duplicate() if line.get("prop_rect", null) is Array else []
 elif line.has("prop_layout") or line.has("prop_rect"):
  if line.has("prop_layout"): _prop_layout = str(line.prop_layout)
  if line.has("prop_rect") and line.prop_rect is Array: _prop_rect = line.prop_rect.duplicate()
 _refresh_props()
 var effect_name: String = str(line.get("effect",""))
 if effect_name=="lean":
  _portrait.position += Vector2(45,12)
  _portrait.rotation_degrees = -2
 if effect_name=="sway": _sway_time=1.5
 if effect_name=="cuddle":
  _cuddled=true
  _portrait.position=_portrait_origin+Vector2(80,135)
  _portrait.rotation_degrees=-7
 if effect_name in ["shake","attack"]:
  _shake = create_tween()
  for offset in [Vector2(-12,2),Vector2(12,-2),Vector2(-7,1),Vector2(7,0),Vector2.ZERO]:
   _shake.tween_property(_portrait,"position",_portrait_origin+offset,.055)
 if effect_name in ["flash","attack"]:
  _trigger_flash(Color(1,1,1,0.65), 0.6)
 if effect_name in ["heavy_shake","sapphire_slash","golden_barrier","golden_shatter","bond_burst","architect_cast","architect_hit"]:
  _play_combat_effect(effect_name)
 _history.append({"index":index})
 _choosing = line.has("choices")
 _choices.hide()
 for child in _choices.get_children():
  _choices.remove_child(child)
  child.queue_free()
 if _choosing:
  _skip = false
  for option in line.choices:
   _button(_choices,_localized(option),_choose.bind(option),Vector2(1000,80))
 _play_voice(_voice,line)
 _refresh_buttons()

func _set_scene(key: String) -> void:
 if key==_scene_key: return
 var scenes: Dictionary = _chapter.get("scenes",{})
 if not scenes.has(key): return
 var scene: Dictionary = scenes[key]
 _scene_key=key
 _cuddled=key=="sleep"
 _sway_time=0
 _profile=_chapter.get("portrait_profiles",{}).get(str(scene.get("profile","default")),{})
 if not _profile.is_empty():
  _body.texture=load(str(_profile.body))
  # Face rectangles use source-image pixels. Scale the shared parent so the
  # body and expression follow the same transform, including non-uniform fits.
  _body.size=_body.texture.get_size()
  _portrait.size=_body.size
  _face.position=Vector2(_profile.face_position[0],_profile.face_position[1])
  _face.size=Vector2(_profile.face_size[0],_profile.face_size[1])
  var use_battle_origin: bool = str(scene.get("layout", "")) == "battle" or key == "battle"
  var origin_arr: Array = _profile.get("battle_origin", _profile.origin) if use_battle_origin else _profile.origin
  _portrait_origin=Vector2(origin_arr[0],origin_arr[1])
  _portrait.scale=Vector2(_profile["size"][0],_profile["size"][1])/_body.size*float(_profile.scale)
 _background.texture=load(str(scene.background))
 _background_material.set_shader_parameter("lighten",scene.get("lighten",false))
 _curtain.visible=scene.get("blackout",false)
 _fire_glow.visible=scene.get("lighten",false)
 _transition=.42
 _background.modulate.a=.1
 _prop_keys=[]
 _prop_layout="auto"
 _prop_rect=[]
 _refresh_props()
 if not bool(scene.get("keep_opponent", false)) and key!="battle": _set_opponent("none")

func _set_opponent(state: String) -> void:
 if _opponent_tween!=null: _opponent_tween.kill()
 if state=="none":
  _active_opponent_data = {}
  _opponent_hover = false
  _opponent.hide()
  _opponent_name.hide()
  return
 var data: Dictionary = _chapter.get("opponent",{})
 var action: String = state
 if state.contains(":"):
  var parts = state.split(":", false, 1)
  data = _chapter.get("opponents",{}).get(parts[0], data)
  action = parts[1] if parts.size() > 1 else "idle"
 if data.is_empty(): return
 _active_opponent_data = data
 _opponent.texture=load(str(data.texture))
 _opponent_name.text=_localized(data.label)
 var label_hex: String = str(data.get("label_color", ""))
 _opponent_name.add_theme_color_override("font_color", Color(label_hex) if not label_hex.is_empty() else Color.WHITE)
 var rect_arr = data.get("rect", [1210, 122, 580, 550])
 _opponent_base_pos = Vector2(float(rect_arr[0]), float(rect_arr[1]))
 var opp_size := Vector2(float(rect_arr[2]), float(rect_arr[3]))
 _opponent.position = _opponent_base_pos
 _opponent.size = opp_size
 var name_rect = data.get("name_rect", [])
 if name_rect is Array and name_rect.size() == 4:
  _opponent_name.position = Vector2(float(name_rect[0]), float(name_rect[1]))
  _opponent_name.size = Vector2(float(name_rect[2]), float(name_rect[3]))
 else:
  var name_y: float = float(data.get("name_y", _opponent_base_pos.y - 38.0))
  _opponent_name.position = Vector2(_opponent_base_pos.x, name_y)
  _opponent_name.size = Vector2(opp_size.x, 42.0)
 _opponent_hover = bool(data.get("hover", false))
 _opponent.show()
 _opponent_name.visible=not _hidden
 _opponent.modulate=Color.WHITE
 if action=="hurt":
  _opponent_tween=create_tween()
  _opponent_tween.tween_property(_opponent,"modulate",Color(1.4,0.75,0.75,1.0),.06)
  _opponent_tween.parallel().tween_property(_opponent,"position:x",_opponent_base_pos.x+24.0,.06)
  _opponent_tween.tween_property(_opponent,"position:x",_opponent_base_pos.x-18.0,.07)
  _opponent_tween.parallel().tween_property(_opponent,"modulate",Color.WHITE,.14)
  _opponent_tween.tween_property(_opponent,"position:x",_opponent_base_pos.x,.10)
 elif action=="defeated":
  _opponent_hover = false
  _opponent_name.hide()
  _opponent_tween=create_tween()
  _opponent_tween.tween_property(_opponent,"modulate:a",0,1.1)
  _opponent_tween.tween_callback(_opponent.hide)

func _refresh_props() -> void:
 if _props_layer==null: return
 for child in _props_layer.get_children():
  _props_layer.remove_child(child)
  child.queue_free()
 var catalogue: Dictionary=_chapter.get("props",{})
 var items: Array[Dictionary]=[]
 for key in _prop_keys:
  if not catalogue.has(key): continue
  var data: Dictionary=catalogue[key]
  if str(data.get("kind","prop"))=="card": continue
  items.append(data)
  if items.size()>=3: break
 if items.is_empty():
  _props_layer.hide()
  return
 var layout: String = _prop_layout
 if layout=="auto":
  if not _portrait.visible and not _opponent.visible:
   layout="center"
  elif _opponent.visible:
   layout="center"
  elif items.size()==1:
   layout="right"
  else:
   layout="sides"
 var rects: Array[Rect2]=[]
 if _prop_rect.size()==4:
  var base_rect := Rect2(float(_prop_rect[0]),float(_prop_rect[1]),float(_prop_rect[2]),float(_prop_rect[3]))
  for i in items.size():
   rects.append(Rect2(base_rect.position+Vector2(i*(base_rect.size.x+20.0),0.0),base_rect.size))
 else:
  match layout:
   "center":
    if items.size()==1:
     rects.append(Rect2(820,220,280,280))
    else:
     var sz := 240.0
     var gap := 48.0
     var total_w := items.size()*sz+(items.size()-1)*gap
     var start_x := (DESIGN.x-total_w)*0.5
     for i in items.size():
      rects.append(Rect2(start_x+i*(sz+gap),240,sz,sz))
   "left":
    if items.size()==1:
     rects.append(Rect2(170,260,240,240))
    else:
     for i in items.size():
      rects.append(Rect2(160,160+i*250,220,220))
   "right":
    if items.size()==1:
     rects.append(Rect2(1510,260,240,240))
    else:
     for i in items.size():
      rects.append(Rect2(1540,160+i*250,220,220))
   _:
    # "sides": prefer right first, then left, then secondary right.
    var slots: Array[Rect2]=[
     Rect2(1510,260,240,240),
     Rect2(170,260,240,240),
     Rect2(1510,515,210,210)
    ]
    for i in items.size():
     rects.append(slots[mini(i,slots.size()-1)])
 for i in items.size():
  var picture=_texture(_props_layer,str(items[i].texture),rects[i])
  picture.stretch_mode=TextureRect.STRETCH_KEEP_ASPECT_CENTERED
 _props_layer.visible=not _hidden and _props_layer.get_child_count()>0

func _play_voice(player: AudioStreamPlayer,line: Dictionary) -> void:
 player.stop()
 if not line.has("voice"): return
 var path = _voice_root+str(line.voice)
 if ResourceLoader.exists(path):
  player.stream = load(path)
  player.volume_db = -80 if _muted else -2
  player.play()

func _choose(option: Dictionary) -> void:
 if not _choosing: return
 _choosing = false
 _history.append({"choice":option})
 _choices.hide()
 _show_line(_index+1)

func _process(delta: float) -> void:
 if _closing or _index<0: return
 if _transition>0:
  _transition = maxf(0,_transition-delta)
  _background.modulate.a = 1-_transition/.42*.9
 _visual_time+=delta
 if _fire_glow.visible:
  _fire_glow.scale=Vector2.ONE*(1+.015*sin(_visual_time*2.1))
  _fire_glow.modulate.a=.8+.08*sin(_visual_time*3.3)
 if _sway_time>0:
  _sway_time=maxf(0,_sway_time-delta)
  _portrait.rotation_degrees=sin(_visual_time*4.5)*1.6*_sway_time/1.5
 if _opponent_hover and _opponent.visible and (_opponent_tween == null or not _opponent_tween.is_running()):
  _opponent.position.y = _opponent_base_pos.y + sin(_visual_time * 1.9) * 9.0
 if _stage_shake_time > 0.0:
  _stage_shake_time = maxf(0.0, _stage_shake_time - delta)
  var decay: float = _stage_shake_time / maxf(0.001, _stage_shake_duration)
  var amp: float = _stage_shake_strength * decay
  var factor: float = _design.scale.x
  _design.position = _design_base_pos + Vector2(sin(_visual_time * 67.0) * amp, cos(_visual_time * 53.0) * amp * 0.7) * factor
  if _stage_shake_time <= 0.0:
   _design.position = _design_base_pos
 _update_oath_particles(delta)
 _update_oath_cg(delta)
 if _history_open or _confirm_open or _hidden or _finished: return
 if _cg_active: return
 _elapsed+=delta
 _typed+=delta*(48.0 if _language=="eng" else 32.0)
 var count = _text.get_total_character_count()
 _text.visible_characters = mini(count,int(_typed))
 if _choosing:
  if _text.visible_characters>=count: _choices.show()
  return
 if _oath_wear_active:
  return
 var reading = maxf(2.2,float(count)/(17.5 if _language=="eng" else 8.5)+.8)
 if _lines[_index].get("end_chapter",false) and _elapsed>=reading:
  _complete_chapter()
  return
 if _skip and _elapsed>=.22:
  _show_line(_index+1)
  return
 if _auto and _elapsed>=reading and _text.visible_characters>=count and not _voice.playing:
  # An additional beat after the actual decoded voice finishes.
  var spoken = float(_lines[_index].get("voice_seconds",0))
  if _elapsed>=maxf(reading,spoken+.65): _show_line(_index+1)

func advance() -> void:
 if _hidden:
  _toggle_hidden()
  return
 if _history_open or _confirm_open or _finished: return
 if _cg_active:
  if not _cg_fading_out and (_cg_expanded or _cg_time >= 3.2):
   _finish_oath_cg()
  return
 var count = _text.get_total_character_count()
 if _text.visible_characters<count:
  _typed = count
  _text.visible_characters = count
  if _choosing: _choices.show()
 elif _oath_wear_active:
  return
 elif not _choosing: _show_line(_index+1)

func _on_surface_input(event: InputEvent) -> void:
 if _oath_wear_active and not _hidden and not _history_open and not _confirm_open and not _finished:
  if _oath_wear_completing:
   if event is InputEventMouseButton: accept_event()
   return
  if event is InputEventMouseButton and event.button_index == MOUSE_BUTTON_LEFT:
   var design_pos: Vector2 = _to_design_pos(event.position)
   if event.pressed:
    if design_pos.distance_to(_oath_ring_center()) <= 135.0:
     _oath_ring_dragging = true
     _oath_ring_drag_offset = _oath_ring_center() - design_pos
     _set_oath_drag_arrows_visible(false)
     accept_event()
     return
    var count = _text.get_total_character_count()
    if _text.visible_characters < count:
     _typed = count
     _text.visible_characters = count
    accept_event()
    return
   elif _oath_ring_dragging:
    _release_ring_drag()
    accept_event()
    return
 if event is InputEventMouseButton and event.button_index==MOUSE_BUTTON_LEFT and event.pressed:
  accept_event()
  advance()

func _input(event: InputEvent) -> void:
 if _oath_wear_active and not _oath_wear_completing and not _hidden and not _history_open and not _confirm_open and not _finished:
  if event is InputEventMouseMotion and _oath_ring_dragging:
   _update_ring_drag(_to_design_pos(get_local_mouse_position()))
   get_viewport().set_input_as_handled()
   return
  if event is InputEventMouseButton and event.button_index == MOUSE_BUTTON_LEFT and not event.pressed and _oath_ring_dragging:
   _release_ring_drag()
   get_viewport().set_input_as_handled()
   return
 # Consume narrative keys before native timeline inspector/controller callbacks.
 if event is InputEventKey and event.pressed and not event.echo:
  if _language_selector.get_popup().visible: return
  if event.keycode==KEY_ESCAPE:
   get_viewport().set_input_as_handled()
   if _history_open: _close_history()
   elif _confirm_open: _cancel_exit()
   elif _hidden: _toggle_hidden()
   elif _finished: close_reader()
   else: _ask_exit()
  elif event.keycode in [KEY_SPACE,KEY_ENTER,KEY_KP_ENTER]:
   if _hidden:
    get_viewport().set_input_as_handled()
    advance()
    return
   # Enter activates a focused choice/modal button through the GUI instead.
   if _choosing or _confirm_open or _finished or _history_open: return
   if event.keycode in [KEY_ENTER,KEY_KP_ENTER] and get_viewport().gui_get_focus_owner() is BaseButton: return
   get_viewport().set_input_as_handled()
   if _oath_wear_active:
    var count = _text.get_total_character_count()
    if _text.visible_characters < count:
     _typed = count
     _text.visible_characters = count
    elif not _oath_wear_completing:
     _animate_ring_wear_keyboard()
    return
   advance()

func _toggle_hidden() -> void:
 if _history_open or _confirm_open or _finished: return
 _hidden = not _hidden
 _dialogue.visible = not _hidden and not _cg_active
 _title.visible = not _hidden and not _cg_active
 _toolbar.visible = not _hidden and not _cg_active
 _props_layer.visible = not _hidden and _props_layer.get_child_count() > 0
 _opponent_name.visible = not _hidden and _opponent.visible
 _choices.visible = not _hidden and _choosing and _text.visible_characters>=_text.get_total_character_count()
 if _oath_drag_guide != null:
  _oath_drag_guide.visible = not _hidden and _oath_wear_active and not _oath_wear_completing
 if _cg_hint != null:
  _cg_hint.visible = not _hidden and _cg_active
 _refresh_buttons()

func _toggle_auto() -> void:
 _auto = not _auto
 _skip = false
 _refresh_buttons()

func _toggle_skip() -> void:
 if _choosing or _oath_wear_active or _cg_active: return
 _skip = not _skip
 _auto = false
 _refresh_buttons()

func _toggle_mute() -> void:
 _muted = not _muted
 # Muting keeps the voice clock running; auto mode retains the same cadence.
 _voice.volume_db = -80 if _muted else -2
 _replay.volume_db = -80 if _muted else -2
 _oath_bgm.volume_db = -80 if _muted else -9.5
 _oath_sfx.volume_db = -80 if _muted else -3
 _oath_bell.volume_db = -80 if _muted else -4
 _refresh_buttons()

func _set_language(language: String) -> void:
 if not COPY.has(language) or _closing: return
 _language = language
 _refresh_fonts()
 _title.text = _localized(_chapter.title)
 var cur_line: Dictionary = _lines[_index] if _index >= 0 and _index < _lines.size() else {}
 _text.text = _format_story_bbcode(_localized(cur_line.get("text", "")))
 _name.text = _copy(str(cur_line.get("speaker", "narrator")))
 _typed = _text.get_total_character_count()
 _text.visible_characters = int(_typed)
 if _choosing and cur_line.has("choices"):
  for i in _choices.get_child_count(): _choices.get_child(i).text = _localized(cur_line.choices[i])
 var opp_label = _active_opponent_data.get("label", _chapter.get("opponent",{}).get("label",{}))
 _opponent_name.text = _localized(opp_label)
 _refresh_props()
 _refresh_buttons()

func _open_history() -> void:
 if _history_open or _finished: return
 _history_open = true
 _voice.stream_paused = true
 _oath_bgm.stream_paused = true
 for child in _history_rows.get_children():
  _history_rows.remove_child(child)
  child.queue_free()
 for entry in _history:
  var line: Dictionary = _lines[entry.index] if entry.has("index") else {"speaker":"commander","text":entry.choice}
  var panel = PanelContainer.new()
  panel.add_theme_stylebox_override("panel",_style(Color(.10,.17,.24,.98),Color(.35,.51,.62,.5)))
  _history_rows.add_child(panel)
  var margin = MarginContainer.new()
  margin.add_theme_constant_override("margin_top",16)
  margin.add_theme_constant_override("margin_bottom",18)
  panel.add_child(margin)
  var column = VBoxContainer.new()
  margin.add_child(column)
  var heading = HBoxContainer.new()
  column.add_child(heading)
  var speaker = Label.new()
  speaker.text = _copy(line.speaker)
  speaker.size_flags_horizontal = Control.SIZE_EXPAND_FILL
  speaker.add_theme_font_size_override("font_size",27)
  speaker.add_theme_color_override("font_color", ARCHITECT_RED if str(line.speaker)=="architect" else Color(.49,.85,1))
  heading.add_child(speaker)
  if line.has("voice"): _button(heading,_copy("replay"),_play_voice.bind(_replay,line),Vector2(112,44))
  var body = RichTextLabel.new()
  body.bbcode_enabled = true
  body.fit_content = true
  body.scroll_active = false
  body.mouse_filter = Control.MOUSE_FILTER_IGNORE
  body.text = _format_story_bbcode(_localized(line.text))
  body.size_flags_horizontal = Control.SIZE_EXPAND_FILL
  body.add_theme_font_size_override("normal_font_size",28)
  body.add_theme_font_size_override("bold_font_size",28)
  body.add_theme_font_size_override("italics_font_size",28)
  body.add_theme_font_size_override("bold_italics_font_size",28)
  body.add_theme_color_override("default_color",Color.WHITE)
  column.add_child(body)
 if _font != null: _apply_font(_history_rows)
 _history_panel.show()
 _history_panel.get_node("Back").grab_focus()
 call_deferred("_scroll_history_bottom")

func _scroll_history_bottom() -> void:
 await get_tree().process_frame
 if is_instance_valid(_scroll): _scroll.scroll_vertical = int(_scroll.get_v_scroll_bar().max_value)

func _close_history() -> void:
 _history_open = false
 _history_panel.hide()
 _replay.stop()
 _voice.stream_paused = false
 _oath_bgm.stream_paused = false
 get_viewport().gui_release_focus()

func _ask_exit() -> void:
 if _finished:
  close_reader()
  return
 _confirm_open = true
 _voice.stream_paused = true
 _oath_bgm.stream_paused = true
 _confirm.show()
 _confirm.get_node("Cancel").grab_focus()

func _cancel_exit() -> void:
 _confirm_open = false
 _confirm.hide()
 _voice.stream_paused = false
 _oath_bgm.stream_paused = false
 get_viewport().gui_release_focus()

func _complete_chapter() -> void:
 if _finished or _closing: return
 _finished = true
 completed.emit()
 close_reader()

func close_reader() -> void:
 if _closing: return
 _closing = true
 _oath_bgm_active = false
 _stop_oath_cg()
 _voice.stop()
 _replay.stop()
 _oath_bgm.stop()
 _oath_sfx.stop()
 _oath_bell.stop()
 hide()
 closed.emit()
 queue_free()

func _exit_tree() -> void:
 _oath_bgm_active = false
 if is_instance_valid(_cg_video): _cg_video.stop()
 if is_instance_valid(_voice): _voice.stop()
 if is_instance_valid(_replay): _replay.stop()
 if is_instance_valid(_oath_bgm): _oath_bgm.stop()
 if is_instance_valid(_oath_sfx): _oath_sfx.stop()
 if is_instance_valid(_oath_bell): _oath_bell.stop()
 if _shake != null: _shake.kill()
 if _fade != null: _fade.kill()
 if _opponent_tween != null: _opponent_tween.kill()
 if _oath_tween != null: _oath_tween.kill()
 if _cg_tween != null: _cg_tween.kill()
 if _duel_tween != null: _duel_tween.kill()

func _build_cg_layer() -> void:
 _cg_layer = _control(_design, Rect2(Vector2.ZERO, DESIGN))
 _cg_layer.hide()
 _cg_backdrop = ColorRect.new()
 _cg_backdrop.size = DESIGN
 _cg_backdrop.color = Color(0.03, 0.05, 0.09, 0.94)
 _cg_backdrop.mouse_filter = Control.MOUSE_FILTER_IGNORE
 _cg_layer.add_child(_cg_backdrop)
 _cg_clip = _control(_cg_layer, Rect2(360, 150, 1200, 720))
 _cg_clip.clip_contents = true
 _cg_video = VideoStreamPlayer.new()
 _cg_video.expand = true
 _cg_video.loop = true
 _cg_video.volume_db = -80.0
 _cg_video.mouse_filter = Control.MOUSE_FILTER_IGNORE
 _cg_video.position = Vector2(-1186, -552)
 _cg_video.size = Vector2(2880, 2400)
 _cg_clip.add_child(_cg_video)
 _cg_frame_border = Panel.new()
 _cg_frame_border.position = Vector2(358, 148)
 _cg_frame_border.size = Vector2(1204, 724)
 _cg_frame_border.mouse_filter = Control.MOUSE_FILTER_IGNORE
 var border_box := StyleBoxFlat.new()
 border_box.bg_color = Color(0, 0, 0, 0)
 border_box.border_color = Color(1.0, 0.96, 0.84, 0.72)
 border_box.set_border_width_all(2)
 border_box.set_corner_radius_all(4)
 _cg_frame_border.add_theme_stylebox_override("panel", border_box)
 _cg_layer.add_child(_cg_frame_border)
 _cg_hint = _label(_cg_layer, "", Rect2(1280, 1020, 560, 34), 22)
 _cg_hint.horizontal_alignment = HORIZONTAL_ALIGNMENT_RIGHT
 _cg_hint.add_theme_color_override("font_color", Color(1.0, 0.98, 0.92, 0.92))
 _cg_hint.add_theme_constant_override("outline_size", 3)
 _cg_hint.add_theme_color_override("font_outline_color", Color(0.02, 0.03, 0.06, 0.85))
 _cg_hint.modulate.a = 0.0

func _start_oath_cg(video_path: String, auto_duration: float = 20.0) -> void:
 _stop_oath_cg()
 var path: String = video_path if not video_path.is_empty() else OATH_VIDEO
 if not ResourceLoader.exists(path):
  push_warning("[JanusStory] Missing CG video: " + path)
  call_deferred("_show_line", _index + 1)
  return
 var stream = load(path)
 if not stream is VideoStream:
  push_warning("[JanusStory] Invalid CG VideoStream: " + path)
  call_deferred("_show_line", _index + 1)
  return
 _cg_active = true
 _cg_fading_out = false
 _cg_expanded = false
 _cg_time = 0.0
 _cg_auto_duration = maxf(8.0, auto_duration)
 _dialogue.hide()
 _title.hide()
 _toolbar.hide()
 if not _oath_bgm.playing:
  _oath_bgm_active = true
  _play_oath_audio(_oath_bgm, "bgm_oath.ogg", -9.5)
 _cg_video.stream = stream
 _cg_video.loop = true
 if _cg_video.is_inside_tree():
  _cg_video.paused = false
 _cg_video.position = Vector2(-1560, -700)
 _cg_video.size = Vector2(3360, 2800)
 if _cg_video.is_inside_tree():
  _cg_video.play()
 _cg_clip.position = Vector2(440, 180)
 _cg_clip.size = Vector2(1040, 620)
 _cg_frame_border.position = Vector2(438, 178)
 _cg_frame_border.size = Vector2(1044, 624)
 _cg_frame_border.modulate.a = 0.88
 _cg_hint.text = _copy("next")
 _cg_hint.visible = not _hidden
 _cg_hint.modulate.a = 0.0
 _cg_layer.show()
 _cg_layer.modulate.a = 0.0

func _update_oath_cg(delta: float) -> void:
 if not _cg_active: return
 var paused_now: bool = _history_open or _confirm_open
 if is_instance_valid(_cg_video) and _cg_video.is_inside_tree() and _cg_video.paused != paused_now:
  _cg_video.paused = paused_now
 if paused_now: return
 _cg_time += delta
 if not _cg_fading_out:
  # Fade in smoothly over 1.25s
  _cg_layer.modulate.a = clampf(smoothstep(0.0, 1.25, _cg_time), 0.0, 1.0)
  if _cg_time < 2.8:
   # Phase 1 (0.0 -> 2.8s): Intimate close-up on Janus's sparkling eyes, blushing cheeks & blue-white roses
   var p1: float = smoothstep(0.0, 2.8, _cg_time)
   _cg_clip.position = Vector2(440, 180)
   _cg_clip.size = Vector2(1040, 620)
   _cg_frame_border.position = Vector2(438, 178)
   _cg_frame_border.size = Vector2(1044, 624)
   _cg_frame_border.modulate.a = 0.88
   _cg_video.size = Vector2(3360, 2800).lerp(Vector2(3120, 2600), p1)
   _cg_video.position = Vector2(-1560, -700).lerp(Vector2(-1410, -620), p1)
  elif _cg_time < 5.6:
   # Phase 2 (2.8 -> 5.6s): Smoothly expand to fill the entire screen with Janus occupying the majority
   var p2: float = smoothstep(2.8, 5.6, _cg_time)
   _cg_clip.position = Vector2(440, 180).lerp(Vector2.ZERO, p2)
   _cg_clip.size = Vector2(1040, 620).lerp(DESIGN, p2)
   _cg_frame_border.position = _cg_clip.position - Vector2(2, 2)
   _cg_frame_border.size = _cg_clip.size + Vector2(4, 4)
   _cg_frame_border.modulate.a = lerpf(0.88, 0.0, clampf(p2 * 1.4, 0.0, 1.0))
   _cg_video.size = Vector2(3120, 2600).lerp(Vector2(1920, 1600), p2)
   _cg_video.position = Vector2(-1410, -620).lerp(Vector2(0, -185), p2)
  else:
   # Phase 3 (5.6s+): Full-screen seamless loop with gentle dreamy vertical breathing drift
   _cg_expanded = true
   _cg_clip.position = Vector2.ZERO
   _cg_clip.size = DESIGN
   _cg_frame_border.modulate.a = 0.0
   _cg_video.size = Vector2(1920, 1600)
   var drift_t: float = _cg_time - 5.6
   _cg_video.position = Vector2(0.0, -185.0 + sin(drift_t * 0.52) * 58.0)
   _cg_hint.modulate.a = clampf(drift_t / 0.65, 0.0, 0.85)
 if not _cg_fading_out and _cg_time >= _cg_auto_duration:
  _finish_oath_cg()

func _finish_oath_cg() -> void:
 if not _cg_active or _cg_fading_out: return
 _cg_fading_out = true
 _oath_bgm_active = false
 if _cg_tween != null: _cg_tween.kill()
 # Clear church feathers/rays beneath the video before cross-dissolving into the diary cabin
 _oath_feathers_active = false
 if _oath_feathers_root != null: _oath_feathers_root.hide()
 if _oath_rays != null: _oath_rays.hide()
 if _oath_veil != null: _oath_veil.hide()
 # Advance to the diary scene right underneath the still-opaque CG layer for a seamless cross-dissolve
 _cg_active = false
 _show_line(_index + 1)
 _dialogue.visible = not _hidden
 _dialogue.modulate.a = 0.0
 _title.visible = not _hidden
 _title.modulate.a = 0.0
 _toolbar.visible = not _hidden
 _toolbar.modulate.a = 0.0
 _cg_tween = create_tween().set_parallel(true)
 _cg_tween.tween_property(_cg_layer, "modulate:a", 0.0, 1.35).set_trans(Tween.TRANS_SINE).set_ease(Tween.EASE_IN_OUT)
 _cg_tween.tween_property(_dialogue, "modulate:a", 1.0, 1.05).set_delay(0.35)
 _cg_tween.tween_property(_title, "modulate:a", 1.0, 1.05).set_delay(0.35)
 _cg_tween.tween_property(_toolbar, "modulate:a", 1.0, 1.05).set_delay(0.35)
 if _oath_bgm.playing:
  _cg_tween.tween_property(_oath_bgm, "volume_db", -50.0, 1.35)
 _cg_tween.chain().tween_callback(func():
  _cg_fading_out = false
  if is_instance_valid(_cg_video): _cg_video.stop()
  if _cg_layer != null: _cg_layer.hide()
  if is_instance_valid(_oath_bgm): _oath_bgm.stop()
 )

func _stop_oath_cg() -> void:
 if _cg_tween != null: _cg_tween.kill()
 _cg_active = false
 _cg_fading_out = false
 _cg_expanded = false
 _cg_time = 0.0
 if is_instance_valid(_cg_video):
  if _cg_video.is_inside_tree() and _cg_video.paused:
   _cg_video.paused = false
  _cg_video.stop()
 if _cg_layer != null:
  _cg_layer.hide()
  _cg_layer.modulate.a = 1.0
 if _dialogue != null:
  _dialogue.modulate.a = 1.0
  _dialogue.visible = not _hidden
 if _title != null:
  _title.modulate.a = 1.0
  _title.visible = not _hidden
 if _toolbar != null:
  _toolbar.modulate.a = 1.0
  _toolbar.visible = not _hidden

func _load_optional(path: String) -> Texture2D:
 return load(path) if ResourceLoader.exists(path) else null

func _build_oath_back() -> void:
 _oath_back = _control(_design, Rect2(Vector2.ZERO, DESIGN))
 var add_mat = CanvasItemMaterial.new()
 add_mat.blend_mode = CanvasItemMaterial.BLEND_MODE_ADD
 _oath_rays = _texture(_oath_back, "", Rect2(0, 0, DESIGN.x, DESIGN.y))
 _oath_rays.stretch_mode = TextureRect.STRETCH_KEEP_ASPECT_COVERED
 _oath_rays.material = add_mat
 _oath_rays.hide()
 _oath_veil = _texture(_oath_back, "", Rect2(0, 0, DESIGN.x, DESIGN.y))
 _oath_veil.stretch_mode = TextureRect.STRETCH_KEEP_ASPECT_COVERED
 _oath_veil.material = add_mat
 _oath_veil.hide()

func _build_oath_front() -> void:
 _oath_front = _control(_design, Rect2(Vector2.ZERO, DESIGN))
 var add_mat = CanvasItemMaterial.new()
 add_mat.blend_mode = CanvasItemMaterial.BLEND_MODE_ADD
 _oath_feathers_root = _control(_oath_front, Rect2(Vector2.ZERO, DESIGN))
 _oath_feathers_root.hide()
 var halo_grad := Gradient.new()
 halo_grad.offsets = PackedFloat32Array([0.0, 0.24, 0.56, 0.82, 1.0])
 halo_grad.colors = PackedColorArray([
  Color(1.0, 0.99, 0.96, 0.96),
  Color(1.0, 0.96, 0.90, 0.80),
  Color(1.0, 0.91, 0.84, 0.36),
  Color(0.96, 0.88, 0.92, 0.10),
  Color(0.96, 0.88, 0.92, 0.0)
 ])
 var halo_tex := GradientTexture2D.new()
 halo_tex.gradient = halo_grad
 halo_tex.fill = GradientTexture2D.FILL_RADIAL
 halo_tex.fill_from = Vector2(0.5, 0.5)
 halo_tex.fill_to = Vector2(0.98, 0.5)
 halo_tex.width = 512
 halo_tex.height = 512
 _oath_door_light = _texture(_oath_front, "", Rect2(-440, -860, 2800, 2800))
 _oath_door_light.texture = halo_tex
 _oath_door_light.stretch_mode = TextureRect.STRETCH_KEEP_ASPECT_CENTERED
 _oath_door_light.pivot_offset = Vector2(1400, 1400)
 _oath_door_light.hide()
 _oath_ringbox = _texture(_oath_front, "", Rect2(1380, 220, 340, 340))
 _oath_ringbox.stretch_mode = TextureRect.STRETCH_KEEP_ASPECT_CENTERED
 _oath_ringbox.pivot_offset = Vector2(170, 170)
 _oath_ringbox.hide()
 _oath_wear_backdrop = ColorRect.new()
 _oath_wear_backdrop.size = DESIGN
 _oath_wear_backdrop.color = Color(0.08, 0.06, 0.14, 0.56)
 _oath_wear_backdrop.mouse_filter = Control.MOUSE_FILTER_IGNORE
 _oath_front.add_child(_oath_wear_backdrop)
 _oath_wear_backdrop.hide()
 _oath_hand = _texture(_oath_front, "", OATH_HAND_RECT)
 _oath_hand.stretch_mode = TextureRect.STRETCH_KEEP_ASPECT_CENTERED
 _oath_hand.pivot_offset = OATH_HAND_RECT.size * 0.5
 _oath_hand.hide()
 _oath_drag_guide = _control(_oath_front, Rect2(Vector2.ZERO, DESIGN))
 _oath_drag_arrows.clear()
 for i in range(3):
  var arrow := _label(_oath_drag_guide, "▲", Rect2(OATH_RING_TARGET_CENTER.x - 28.0, 542.0 - i * 44.0, 56.0, 36.0), 28)
  arrow.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
  arrow.add_theme_color_override("font_color", Color(1.0, 0.94, 0.76, 0.92))
  arrow.add_theme_color_override("font_outline_color", Color(0.24, 0.16, 0.06, 0.9))
  arrow.add_theme_constant_override("outline_size", 4)
  _oath_drag_arrows.append(arrow)
 var hint_panel := Panel.new()
 hint_panel.position = Vector2(540, 682)
 hint_panel.size = Vector2(840, 48)
 hint_panel.mouse_filter = Control.MOUSE_FILTER_IGNORE
 var hint_box := _style(Color(0.05, 0.08, 0.15, 0.88), Color(1.0, 0.91, 0.68, 0.82))
 hint_box.set_corner_radius_all(22)
 hint_panel.add_theme_stylebox_override("panel", hint_box)
 _oath_drag_guide.add_child(hint_panel)
 _oath_drag_hint = _label(hint_panel, "", Rect2(16, 4, 808, 40), 22)
 _oath_drag_hint.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
 _oath_drag_hint.vertical_alignment = VERTICAL_ALIGNMENT_CENTER
 _oath_drag_hint.add_theme_color_override("font_color", Color(1.0, 0.97, 0.88))
 _oath_drag_guide.hide()
 var ring_grad := Gradient.new()
 ring_grad.offsets = PackedFloat32Array([0.0, 0.42, 1.0])
 ring_grad.colors = PackedColorArray([Color(1.0, 0.96, 0.80, 0.85), Color(1.0, 0.88, 0.56, 0.28), Color(1.0, 0.84, 0.45, 0.0)])
 var ring_glow_tex := GradientTexture2D.new()
 ring_glow_tex.gradient = ring_grad
 ring_glow_tex.fill = GradientTexture2D.FILL_RADIAL
 ring_glow_tex.fill_from = Vector2(0.5, 0.5)
 ring_glow_tex.fill_to = Vector2(0.95, 0.5)
 ring_glow_tex.width = 256
 ring_glow_tex.height = 256
 _oath_ring_glow = _texture(_oath_front, "", Rect2(OATH_RING_START_CENTER - Vector2(115, 115), Vector2(230, 230)))
 _oath_ring_glow.texture = ring_glow_tex
 _oath_ring_glow.pivot_offset = Vector2(115, 115)
 _oath_ring_glow.material = add_mat
 _oath_ring_glow.hide()
 _oath_ring = _texture(_oath_front, "", Rect2(OATH_RING_START_CENTER - OATH_RING_SIZE * 0.5, OATH_RING_SIZE))
 _oath_ring.stretch_mode = TextureRect.STRETCH_KEEP_ASPECT_CENTERED
 _oath_ring.pivot_offset = OATH_RING_SIZE * 0.5
 _oath_ring.hide()
 var burst_grad := Gradient.new()
 burst_grad.offsets = PackedFloat32Array([0.0, 0.28, 0.65, 1.0])
 burst_grad.colors = PackedColorArray([Color(1.0, 0.99, 0.92, 0.95), Color(1.0, 0.92, 0.70, 0.62), Color(1.0, 0.86, 0.58, 0.16), Color(1.0, 0.84, 0.50, 0.0)])
 var burst_tex := GradientTexture2D.new()
 burst_tex.gradient = burst_grad
 burst_tex.fill = GradientTexture2D.FILL_RADIAL
 burst_tex.fill_from = Vector2(0.5, 0.5)
 burst_tex.fill_to = Vector2(0.98, 0.5)
 burst_tex.width = 512
 burst_tex.height = 512
 _oath_burst = _texture(_oath_front, "", Rect2(410, -192, 1100, 1100))
 _oath_burst.texture = burst_tex
 _oath_burst.stretch_mode = TextureRect.STRETCH_KEEP_ASPECT_CENTERED
 _oath_burst.pivot_offset = Vector2(550, 550)
 _oath_burst.material = add_mat
 _oath_burst.hide()

func _ensure_oath_textures() -> void:
 if _oath_rays.texture == null:
  _oath_rays.texture = _load_optional(OATH_ART + "oath_light_rays.png")
  _oath_veil.texture = _load_optional(OATH_ART + "oath_veil.png")
  _oath_hand.texture = _load_optional(OATH_ART + "oath_hand.png")
  _oath_ring.texture = _load_optional(OATH_ART + "oath_ring.png")
 if _oath_feathers.is_empty():
  var sharp_list: Array[Texture2D] = []
  var blur_list: Array[Texture2D] = []
  for idx in range(1, 5):
   var ts: Texture2D = _load_optional(OATH_ART + "oath_feather_%d.png" % idx)
   if ts != null: sharp_list.append(ts)
   var tb: Texture2D = _load_optional(OATH_ART + "oath_feather_%d_blur.png" % idx)
   if tb != null: blur_list.append(tb)
  if not sharp_list.is_empty() or not blur_list.is_empty():
   var rng = RandomNumberGenerator.new()
   rng.seed = 20135
   for i in range(24):
    var is_bokeh: bool = i >= 15 and not blur_list.is_empty()
    var pool: Array[Texture2D] = blur_list if is_bokeh else (sharp_list if not sharp_list.is_empty() else blur_list)
    var f = TextureRect.new()
    f.texture = pool[rng.randi_range(0, pool.size() - 1)]
    f.flip_h = rng.randf() < 0.5
    f.expand_mode = TextureRect.EXPAND_IGNORE_SIZE
    f.stretch_mode = TextureRect.STRETCH_KEEP_ASPECT_CENTERED
    f.mouse_filter = Control.MOUSE_FILTER_IGNORE
    var s: float = rng.randf_range(125.0, 210.0) if is_bokeh else rng.randf_range(68.0, 124.0)
    f.size = Vector2(s, s)
    f.pivot_offset = f.size * 0.5
    var x0: float = rng.randf_range(20.0, DESIGN.x - 100.0)
    var y0: float = -s - rng.randf_range(20.0, 1280.0)
    f.position = Vector2(x0, y0)
    f.rotation = rng.randf_range(-0.9, 0.9)
    var alpha: float = rng.randf_range(0.38, 0.64) if is_bokeh else rng.randf_range(0.62, 0.94)
    f.modulate = Color(1.0, 0.99, 0.98, alpha)
    _oath_feathers_root.add_child(f)
    _oath_feathers.append({
     "node": f, "base_x": x0, "y": y0, "size": s,
     "speed": rng.randf_range(54.0, 92.0) if is_bokeh else rng.randf_range(38.0, 74.0),
     "amp": rng.randf_range(44.0, 86.0) if is_bokeh else rng.randf_range(28.0, 66.0),
     "freq": rng.randf_range(0.55, 1.15) if is_bokeh else rng.randf_range(0.72, 1.42),
     "phase": rng.randf_range(0.0, TAU),
     "rot_speed": rng.randf_range(-0.42, 0.42) if is_bokeh else rng.randf_range(-0.65, 0.65)
    })

func _reset_oath_feathers_top() -> void:
 var rng = RandomNumberGenerator.new()
 rng.seed = 20135 + int(Time.get_ticks_msec() % 10000)
 for i in _oath_feathers.size():
  var item: Dictionary = _oath_feathers[i]
  var s: float = float(item.get("size", 110.0))
  # Stagger heights strictly above the top edge so feathers drift in gradually instead of filling the screen at once
  var stagger: float = rng.randf_range(15.0, 140.0) if i < 3 else rng.randf_range(160.0, 1380.0)
  item.y = -s - stagger
  item.base_x = rng.randf_range(40.0, DESIGN.x - 100.0)
  var n: TextureRect = item.node
  n.position = Vector2(item.base_x, item.y)

func _reset_oath_visuals() -> void:
 if _oath_tween != null: _oath_tween.kill()
 _stop_oath_cg()
 _oath_feathers_active = false
 _oath_bgm_active = false
 _oath_wear_active = false
 _oath_wear_completing = false
 _oath_ring_dragging = false
 if is_instance_valid(_oath_bgm): _oath_bgm.stop()
 if is_instance_valid(_oath_sfx): _oath_sfx.stop()
 if is_instance_valid(_oath_bell): _oath_bell.stop()
 if _oath_rays != null: _oath_rays.hide()
 if _oath_veil != null: _oath_veil.hide()
 if _oath_feathers_root != null: _oath_feathers_root.hide()
 if _oath_door_light != null: _oath_door_light.hide()
 if _oath_ringbox != null: _oath_ringbox.hide()
 if _oath_wear_backdrop != null: _oath_wear_backdrop.hide()
 if _oath_hand != null: _oath_hand.hide()
 if _oath_ring_glow != null: _oath_ring_glow.hide()
 if _oath_ring != null: _oath_ring.hide()
 if _oath_drag_guide != null: _oath_drag_guide.hide()
 if _oath_burst != null: _oath_burst.hide()

func _play_oath_audio(player: AudioStreamPlayer, file_name: String, vol_db: float) -> void:
 var p = OATH_AUDIO + file_name
 if ResourceLoader.exists(p):
  var stream = load(p)
  if player == _oath_bgm and stream is AudioStreamOggVorbis:
   stream.loop = true
  player.stream = stream
  player.volume_db = -80 if _muted else vol_db
  player.play()

func _to_design_pos(local_pos: Vector2) -> Vector2:
 var factor: float = maxf(0.001, _design.scale.x)
 return (local_pos - _design.position) / factor

func _oath_ring_center() -> Vector2:
 return _oath_ring.position + _oath_ring.size * 0.5

func _set_oath_ring_center(center: Vector2) -> void:
 _oath_ring.position = center - _oath_ring.size * 0.5
 if _oath_ring_glow != null:
  _oath_ring_glow.position = center - _oath_ring_glow.size * 0.5

func _update_ring_drag(design_pos: Vector2) -> void:
 var target_y: float = clampf(design_pos.y + _oath_ring_drag_offset.y, OATH_RING_TARGET_CENTER.y, OATH_RING_START_CENTER.y + 28.0)
 var target_x: float = clampf(lerpf(design_pos.x + _oath_ring_drag_offset.x, OATH_RING_TARGET_CENTER.x, 0.72), OATH_RING_TARGET_CENTER.x - 52.0, OATH_RING_TARGET_CENTER.x + 52.0)
 var progress: float = clampf((OATH_RING_START_CENTER.y - target_y) / maxf(1.0, OATH_RING_START_CENTER.y - OATH_RING_TARGET_CENTER.y), 0.0, 1.0)
 _set_oath_ring_center(Vector2(target_x, target_y))
 var s: float = lerpf(1.0, 0.74, progress)
 _oath_ring.scale = Vector2(s, s)
 if _oath_ring_glow != null:
  _oath_ring_glow.scale = Vector2.ONE * lerpf(1.0, 1.45, progress)
  _oath_ring_glow.modulate.a = lerpf(0.65, 1.0, progress)
 if target_y <= OATH_RING_TARGET_CENTER.y + 24.0:
  _complete_ring_wear()

func _set_oath_drag_arrows_visible(show_arrows: bool) -> void:
 for arrow in _oath_drag_arrows:
  if is_instance_valid(arrow):
   arrow.visible = show_arrows

func _release_ring_drag() -> void:
 _oath_ring_dragging = false
 if not _oath_wear_active or _oath_wear_completing: return
 _set_oath_drag_arrows_visible(true)
 var tw := create_tween().set_parallel(true)
 var start_top := OATH_RING_START_CENTER - _oath_ring.size * 0.5
 tw.tween_property(_oath_ring, "position", start_top, 0.28).set_trans(Tween.TRANS_SINE).set_ease(Tween.EASE_OUT)
 tw.tween_property(_oath_ring, "scale", Vector2.ONE, 0.28)
 if _oath_ring_glow != null:
  tw.tween_property(_oath_ring_glow, "position", OATH_RING_START_CENTER - _oath_ring_glow.size * 0.5, 0.28).set_trans(Tween.TRANS_SINE).set_ease(Tween.EASE_OUT)
  tw.tween_property(_oath_ring_glow, "scale", Vector2.ONE, 0.28)

func _animate_ring_wear_keyboard() -> void:
 if not _oath_wear_active or _oath_wear_completing: return
 _oath_wear_completing = true
 _oath_ring_dragging = false
 _set_oath_drag_arrows_visible(false)
 if _oath_drag_guide != null: _oath_drag_guide.hide()
 var tw := create_tween().set_parallel(true)
 var target_top := OATH_RING_TARGET_CENTER - _oath_ring.size * 0.5
 tw.tween_property(_oath_ring, "position", target_top, 0.65).set_trans(Tween.TRANS_SINE).set_ease(Tween.EASE_IN_OUT)
 tw.tween_property(_oath_ring, "scale", Vector2(0.74, 0.74), 0.65)
 if _oath_ring_glow != null:
  tw.tween_property(_oath_ring_glow, "position", OATH_RING_TARGET_CENTER - _oath_ring_glow.size * 0.5, 0.65).set_trans(Tween.TRANS_SINE).set_ease(Tween.EASE_IN_OUT)
  tw.tween_property(_oath_ring_glow, "scale", Vector2(1.45, 1.45), 0.65)
 tw.chain().tween_callback(func():
  _oath_wear_completing = false
  _complete_ring_wear()
 )

func _complete_ring_wear() -> void:
 if not _oath_wear_active or _oath_wear_completing: return
 _oath_wear_completing = true
 _oath_ring_dragging = false
 _set_oath_drag_arrows_visible(false)
 if _oath_drag_guide != null: _oath_drag_guide.hide()
 _set_oath_ring_center(OATH_RING_TARGET_CENTER)
 _oath_ring.scale = Vector2(0.74, 0.74)
 _oath_burst.position = OATH_RING_TARGET_CENTER - _oath_burst.size * 0.5
 _oath_burst.show()
 _oath_burst.scale = Vector2(0.35, 0.35)
 _oath_burst.modulate.a = 0.92
 _trigger_flash(Color(1.0, 0.98, 0.92, 0.62), 0.9)
 if _oath_tween != null: _oath_tween.kill()
 _oath_tween = create_tween()
 # Stage 1: Soft golden halo blooms and subsides over the newly worn ring
 _oath_tween.tween_property(_oath_burst, "scale", Vector2(1.8, 1.8), 1.35).set_trans(Tween.TRANS_CUBIC).set_ease(Tween.EASE_OUT)
 _oath_tween.parallel().tween_property(_oath_burst, "modulate:a", 0.0, 1.45)
 if _oath_ring_glow != null:
  _oath_tween.parallel().tween_property(_oath_ring_glow, "scale", Vector2(1.3, 1.3), 1.0)
  _oath_tween.parallel().tween_property(_oath_ring_glow, "modulate:a", 0.42, 1.0)
 # Stage 2: Linger generously admiring the gleaming ring on Janus's finger
 _oath_tween.tween_interval(2.2)
 # Stage 3: Smoothly fade out the hand close-up and advance
 _oath_tween.tween_property(_oath_hand, "modulate:a", 0.0, 0.8)
 _oath_tween.parallel().tween_property(_oath_ring, "modulate:a", 0.0, 0.8)
 if _oath_ring_glow != null:
  _oath_tween.parallel().tween_property(_oath_ring_glow, "modulate:a", 0.0, 0.65)
 if _oath_wear_backdrop != null:
  _oath_tween.parallel().tween_property(_oath_wear_backdrop, "modulate:a", 0.0, 0.8)
 _oath_tween.tween_callback(func():
  _oath_hand.hide()
  _oath_ring.hide()
  if _oath_wear_backdrop != null: _oath_wear_backdrop.hide()
  if _oath_ring_glow != null: _oath_ring_glow.hide()
  _oath_burst.hide()
  _oath_wear_active = false
  _oath_wear_completing = false
  _refresh_buttons()
  if not _closing:
   _show_line(_index + 1)
 )

func _update_oath_particles(delta: float) -> void:
 if _oath_rays != null and _oath_rays.visible:
  _oath_rays.modulate.a = 0.42 + 0.14 * sin(_visual_time * 1.4)
 if _oath_veil != null and _oath_veil.visible:
  _oath_veil.modulate.a = 0.30 + 0.08 * sin(_visual_time * 1.1 + 0.8)
 if _oath_wear_active and not _oath_wear_completing:
  if _oath_hand != null and _oath_hand.visible and (_oath_tween == null or not _oath_tween.is_running()):
   _oath_hand.position.y = OATH_HAND_RECT.position.y + sin(_visual_time * 1.8) * 4.5
  if not _oath_ring_dragging and _oath_ring != null and _oath_ring.visible and (_oath_tween == null or not _oath_tween.is_running()):
   var bob: float = sin(_visual_time * 2.8) * 6.0
   _set_oath_ring_center(OATH_RING_START_CENTER + Vector2(0.0, bob))
   var pulse: float = 1.0 + 0.055 * sin(_visual_time * 3.4)
   _oath_ring.scale = Vector2(pulse, pulse)
   if _oath_ring_glow != null:
    _oath_ring_glow.scale = Vector2.ONE * (0.95 + 0.16 * sin(_visual_time * 3.4))
    _oath_ring_glow.modulate.a = 0.62 + 0.24 * sin(_visual_time * 3.4)
  for i in _oath_drag_arrows.size():
   var arrow: Label = _oath_drag_arrows[i]
   var phase: float = fmod(_visual_time * 1.8 - i * 0.26, 1.0)
   if phase < 0.0: phase += 1.0
   arrow.modulate.a = 0.18 + 0.82 * sin(phase * PI)
 if _oath_feathers_active:
  for item in _oath_feathers:
   item.y += item.speed * delta
   var margin: float = float(item.get("size", 120.0)) + 40.0
   if item.y > DESIGN.y + margin:
    item.y = -margin
   var n: TextureRect = item.node
   n.position = Vector2(item.base_x + sin(_visual_time * item.freq + item.phase) * item.amp, item.y)
   n.rotation += item.rot_speed * delta

func _apply_oath_stage(stage: String) -> void:
 _ensure_oath_textures()
 if _oath_tween != null: _oath_tween.kill()
 _oath_tween = create_tween().set_parallel(true)
 match stage:
  "ringbox_closed":
   _oath_ringbox.texture = _load_optional(OATH_ART + "ringbox_closed.png")
   _oath_ringbox.show()
   _oath_ringbox.modulate.a = 0.0
   _oath_ringbox.scale = Vector2(0.86, 0.86)
   _oath_tween.tween_property(_oath_ringbox, "modulate:a", 1.0, 0.55)
   _oath_tween.tween_property(_oath_ringbox, "scale", Vector2.ONE, 0.55).set_trans(Tween.TRANS_BACK).set_ease(Tween.EASE_OUT)
  "ringbox_open":
   _oath_ringbox.texture = _load_optional(OATH_ART + "ringbox_open.png")
   _oath_ringbox.show()
   _oath_ringbox.modulate.a = 1.0
   _oath_ringbox.scale = Vector2(0.96, 0.96)
   var box_center: Vector2 = _oath_ringbox.position + _oath_ringbox.size * 0.5
   _oath_burst.position = box_center - _oath_burst.size * 0.5
   _oath_burst.show()
   _oath_burst.modulate.a = 0.88
   _oath_burst.scale = Vector2(0.45, 0.45)
   _oath_tween.tween_property(_oath_ringbox, "scale", Vector2.ONE, 0.32).set_trans(Tween.TRANS_BACK).set_ease(Tween.EASE_OUT)
   _oath_tween.tween_property(_oath_burst, "scale", Vector2(1.05, 1.05), 0.85)
   _oath_tween.tween_property(_oath_burst, "modulate:a", 0.0, 0.9)
   _play_oath_audio(_oath_sfx, "sfx_oath_ring.ogg", -3.0)
  "clear_ringbox":
   _oath_tween.tween_property(_oath_ringbox, "modulate:a", 0.0, 0.45)
   _oath_tween.chain().tween_callback(_oath_ringbox.hide)
  "door_open":
   _oath_ringbox.hide()
   _oath_door_light.show()
   _oath_door_light.modulate.a = 0.0
   _oath_door_light.scale = Vector2(0.28, 0.28)
   _oath_tween.kill()
   _oath_tween = create_tween()
   # Giant ultra-soft radial dawn halo expanding gently as a dreamy church transition
   _oath_tween.tween_property(_oath_door_light, "modulate:a", 0.92, 0.95).set_trans(Tween.TRANS_SINE).set_ease(Tween.EASE_OUT)
   _oath_tween.parallel().tween_property(_oath_door_light, "scale", Vector2(1.22, 1.22), 1.1).set_trans(Tween.TRANS_SINE).set_ease(Tween.EASE_OUT)
   _oath_tween.tween_property(_oath_door_light, "modulate:a", 0.0, 1.55).set_trans(Tween.TRANS_SINE).set_ease(Tween.EASE_IN_OUT)
   _oath_tween.parallel().tween_property(_oath_door_light, "scale", Vector2(1.68, 1.68), 1.55).set_trans(Tween.TRANS_SINE).set_ease(Tween.EASE_OUT)
   _oath_tween.tween_callback(_oath_door_light.hide)
   _oath_bgm_active = true
   _play_oath_audio(_oath_bgm, "bgm_oath.ogg", -9.5)
  "church_feathers":
   _oath_ringbox.hide()
   if _oath_door_light.visible:
    var door_fade := create_tween()
    door_fade.tween_property(_oath_door_light, "modulate:a", 0.0, 0.75).set_trans(Tween.TRANS_SINE)
    door_fade.tween_callback(_oath_door_light.hide)
   _oath_rays.show()
   _oath_rays.modulate.a = 0.0
   _oath_veil.show()
   _oath_veil.modulate.a = 0.0
   _reset_oath_feathers_top()
   _oath_feathers_root.show()
   _oath_feathers_root.modulate.a = 1.0
   _oath_feathers_active = true
   _oath_tween.tween_property(_oath_rays, "modulate:a", 0.45, 0.9)
   _oath_tween.tween_property(_oath_veil, "modulate:a", 0.30, 1.1)
  "ring_wear_interactive":
   _oath_ringbox.hide()
   _oath_door_light.hide()
   _portrait.visible = false
   _oath_wear_active = true
   _oath_wear_completing = false
   _oath_ring_dragging = false
   _skip = false
   _set_oath_drag_arrows_visible(true)
   if _oath_wear_backdrop != null:
    _oath_wear_backdrop.show()
    _oath_wear_backdrop.modulate.a = 0.0
    _oath_tween.tween_property(_oath_wear_backdrop, "modulate:a", 1.0, 0.35)
   _oath_hand.show()
   _oath_hand.modulate.a = 0.0
   _oath_hand.position = OATH_HAND_RECT.position - Vector2(0.0, 60.0)
   _oath_hand.scale = Vector2.ONE
   _oath_ring.show()
   _oath_ring.modulate.a = 0.0
   _oath_ring.scale = Vector2(0.88, 0.88)
   _set_oath_ring_center(OATH_RING_START_CENTER + Vector2(0.0, 26.0))
   if _oath_ring_glow != null:
    _oath_ring_glow.show()
    _oath_ring_glow.modulate.a = 0.0
    _oath_ring_glow.scale = Vector2(0.75, 0.75)
   if _oath_drag_guide != null:
    _oath_drag_guide.visible = not _hidden
    _oath_drag_guide.modulate.a = 0.0
    _oath_drag_hint.text = _copy("wear_ring")
   _oath_tween.tween_property(_oath_hand, "modulate:a", 1.0, 0.42)
   _oath_tween.tween_property(_oath_hand, "position", OATH_HAND_RECT.position, 0.48).set_trans(Tween.TRANS_CUBIC).set_ease(Tween.EASE_OUT)
   _oath_tween.tween_property(_oath_ring, "modulate:a", 1.0, 0.4).set_delay(0.08)
   _oath_tween.tween_property(_oath_ring, "position", OATH_RING_START_CENTER - _oath_ring.size * 0.5, 0.45).set_delay(0.08).set_trans(Tween.TRANS_BACK).set_ease(Tween.EASE_OUT)
   _oath_tween.tween_property(_oath_ring, "scale", Vector2.ONE, 0.4).set_delay(0.08)
   if _oath_ring_glow != null:
    _oath_tween.tween_property(_oath_ring_glow, "modulate:a", 0.80, 0.4).set_delay(0.08)
    _oath_tween.tween_property(_oath_ring_glow, "position", OATH_RING_START_CENTER - _oath_ring_glow.size * 0.5, 0.45).set_delay(0.08)
    _oath_tween.tween_property(_oath_ring_glow, "scale", Vector2.ONE, 0.4).set_delay(0.08)
   if _oath_drag_guide != null:
    _oath_tween.tween_property(_oath_drag_guide, "modulate:a", 1.0, 0.35).set_delay(0.18)
   _refresh_buttons()
  "oath_end":
   _oath_bgm_active = false
   _oath_wear_active = false
   _oath_wear_completing = false
   _oath_ring_dragging = false
   if _oath_wear_backdrop != null: _oath_wear_backdrop.hide()
   if _oath_drag_guide != null: _oath_drag_guide.hide()
   if _oath_hand != null: _oath_hand.hide()
   if _oath_ring != null: _oath_ring.hide()
   if _oath_ring_glow != null: _oath_ring_glow.hide()
   _oath_tween.tween_property(_oath_rays, "modulate:a", 0.0, 0.85)
   _oath_tween.tween_property(_oath_veil, "modulate:a", 0.0, 0.85)
   _oath_tween.tween_property(_oath_feathers_root, "modulate:a", 0.0, 0.95)
   if _oath_bgm.playing:
    _oath_tween.tween_property(_oath_bgm, "volume_db", -50.0, 1.2)
   _oath_tween.chain().tween_callback(func():
    _oath_feathers_active = false
    _oath_feathers_root.hide()
    _oath_feathers_root.modulate.a = 1.0
    _oath_rays.hide()
    _oath_veil.hide()
    _oath_bgm.stop()
   )

func _format_story_bbcode(raw: String) -> String:
 var safe: String = raw.replace("[", "[lb]")
 match _language:
  "zhs":
   return safe.replace("建筑师", "[color=" + ARCHITECT_RED_HEX + "]建筑师[/color]")
  "jpn":
   return safe.replace("建築士", "[color=" + ARCHITECT_RED_HEX + "]建築士[/color]")
  "kor":
   return safe.replace("건축가", "[color=" + ARCHITECT_RED_HEX + "]건축가[/color]")
  _:
   var out: String = safe.replace("The Architect", "__ARCH_FULL__").replace("the Architect", "__ARCH_LOW__")
   out = out.replace("Architect", "[color=" + ARCHITECT_RED_HEX + "]Architect[/color]")
   out = out.replace("__ARCH_FULL__", "[color=" + ARCHITECT_RED_HEX + "]The Architect[/color]")
   out = out.replace("__ARCH_LOW__", "the [color=" + ARCHITECT_RED_HEX + "]Architect[/color]")
   return out

func _build_duel_and_vfx() -> void:
 _duel_layer = _control(_design, Rect2(Vector2.ZERO, DESIGN))
 _duel_layer.hide()
 _duel_janus_root = Node2D.new()
 _duel_janus_root.position = Vector2(540, 700)
 _duel_layer.add_child(_duel_janus_root)
 _duel_architect_root = Node2D.new()
 _duel_architect_root.position = Vector2(1380, 750)
 _duel_layer.add_child(_duel_architect_root)
 _vfx_layer = _control(_design, Rect2(Vector2.ZERO, DESIGN))
 var grad := Gradient.new()
 grad.colors = PackedColorArray([Color(1, 1, 1, 1), Color(1, 1, 1, 0.45), Color(1, 1, 1, 0)])
 grad.offsets = PackedFloat32Array([0.0, 0.35, 1.0])
 _vfx_glow_tex = GradientTexture2D.new()
 _vfx_glow_tex.gradient = grad
 _vfx_glow_tex.fill = GradientTexture2D.FILL_RADIAL
 _vfx_glow_tex.fill_from = Vector2(0.5, 0.5)
 _vfx_glow_tex.fill_to = Vector2(1.0, 0.5)
 _vfx_glow_tex.width = 256
 _vfx_glow_tex.height = 256

func _ensure_duel_fighters() -> void:
 if _duel_janus_spine == null and _duel_janus_fallback == null:
  if ClassDB.class_exists("SpineSprite") and ResourceLoader.exists(JANUS_SPINE_DATA):
   var sp: Variant = ClassDB.instantiate("SpineSprite")
   if sp is Node2D:
    var skel: Resource = load(JANUS_SPINE_DATA)
    if skel != null:
     sp.call("set_skeleton_data_res", skel)
     sp.position = Vector2(0, -12)
     sp.scale = Vector2(1.05, 1.05)
     _duel_janus_root.add_child(sp)
     _duel_janus_spine = sp
  if _duel_janus_spine == null:
   var fb := TextureRect.new()
   fb.texture = _load_optional(PORTRAIT)
   fb.expand_mode = TextureRect.EXPAND_IGNORE_SIZE
   fb.stretch_mode = TextureRect.STRETCH_KEEP_ASPECT_CENTERED
   fb.mouse_filter = Control.MOUSE_FILTER_IGNORE
   fb.position = Vector2(-210, -420)
   fb.size = Vector2(420, 440)
   _duel_janus_root.add_child(fb)
   _duel_janus_fallback = fb
 if _duel_architect_spine == null and _duel_architect_fallback == null:
  if ClassDB.class_exists("SpineSprite") and ResourceLoader.exists(ARCHITECT_SPINE_DATA):
   var asp: Variant = ClassDB.instantiate("SpineSprite")
   if asp is Node2D:
    var askel: Resource = load(ARCHITECT_SPINE_DATA)
    if askel != null:
     asp.call("set_skeleton_data_res", askel)
     asp.position = Vector2(0, -10)
     asp.scale = Vector2(0.46, 0.46)
     _duel_architect_root.add_child(asp)
     _duel_architect_spine = asp
  if _duel_architect_spine == null:
   var afb := TextureRect.new()
   afb.texture = _load_optional(ART + "chapter04/architect.png")
   afb.expand_mode = TextureRect.EXPAND_IGNORE_SIZE
   afb.stretch_mode = TextureRect.STRETCH_KEEP_ASPECT_CENTERED
   afb.mouse_filter = Control.MOUSE_FILTER_IGNORE
   afb.position = Vector2(-250, -680)
   afb.size = Vector2(500, 740)
   _duel_architect_root.add_child(afb)
   _duel_architect_fallback = afb

func _play_spine_anim(sp: Node2D, anim_name: String, loop: bool = false, next_anim: String = "", track: int = 0) -> void:
 if sp == null or not is_instance_valid(sp): return
 var st: Variant = sp.call("get_animation_state")
 if st == null: return
 st.call("set_animation", anim_name, loop, track)
 if not next_anim.is_empty():
  st.call("add_animation", next_anim, 0.0, true, track)

func _clear_duel() -> void:
 if _duel_tween != null: _duel_tween.kill()
 _duel_active = false
 if _duel_layer != null: _duel_layer.hide()
 if _duel_janus_root != null:
  _duel_janus_root.position = Vector2(540, 700)
  _duel_janus_root.rotation_degrees = 0.0
  _duel_janus_root.modulate = Color.WHITE
 if _duel_architect_root != null:
  _duel_architect_root.position = Vector2(1380, 750)
  _duel_architect_root.rotation_degrees = 0.0
  _duel_architect_root.modulate = Color.WHITE

func _clear_vfx() -> void:
 _stage_shake_time = 0.0
 if _design != null: _design.position = _design_base_pos
 if _vfx_layer == null: return
 for child in _vfx_layer.get_children():
  _vfx_layer.remove_child(child)
  child.queue_free()

func _trigger_flash(col: Color, duration: float = 0.55) -> void:
 if _fade != null: _fade.kill()
 _flash.color = col
 _fade = create_tween()
 _fade.tween_property(_flash, "color:a", 0.0, duration)

func _screen_shake(strength: float = 18.0, duration: float = 0.35) -> void:
 _stage_shake_strength = maxf(_stage_shake_strength, strength)
 _stage_shake_duration = maxf(0.05, duration)
 _stage_shake_time = _stage_shake_duration

func _spawn_glow_orb(center: Vector2, radius: float, col: Color, duration: float = 0.45, end_scale: float = 1.8) -> void:
 if _vfx_layer == null: return
 var orb := TextureRect.new()
 orb.texture = _vfx_glow_tex
 orb.expand_mode = TextureRect.EXPAND_IGNORE_SIZE
 orb.mouse_filter = Control.MOUSE_FILTER_IGNORE
 orb.size = Vector2(radius * 2.0, radius * 2.0)
 orb.position = center - Vector2(radius, radius)
 orb.pivot_offset = Vector2(radius, radius)
 orb.modulate = col
 var mat := CanvasItemMaterial.new()
 mat.blend_mode = CanvasItemMaterial.BLEND_MODE_ADD
 orb.material = mat
 _vfx_layer.add_child(orb)
 var tw := create_tween().set_parallel(true)
 tw.tween_property(orb, "scale", Vector2.ONE * end_scale, duration).set_trans(Tween.TRANS_CUBIC).set_ease(Tween.EASE_OUT)
 tw.tween_property(orb, "modulate:a", 0.0, duration)
 tw.chain().tween_callback(orb.queue_free)

func _spawn_slash_arc(p0: Vector2, p1: Vector2, col: Color, width: float = 20.0, duration: float = 0.34) -> void:
 if _vfx_layer == null: return
 var line := Line2D.new()
 var mid: Vector2 = (p0 + p1) * 0.5 + Vector2(-36.0, -44.0)
 line.points = PackedVector2Array([p0, p0.lerp(mid, 0.55), mid, mid.lerp(p1, 0.55), p1])
 line.width = width
 line.default_color = col
 line.antialiased = true
 line.begin_cap_mode = Line2D.LINE_CAP_ROUND
 line.end_cap_mode = Line2D.LINE_CAP_ROUND
 var mat := CanvasItemMaterial.new()
 mat.blend_mode = CanvasItemMaterial.BLEND_MODE_ADD
 line.material = mat
 _vfx_layer.add_child(line)
 var tw := create_tween().set_parallel(true)
 tw.tween_property(line, "width", 2.0, duration)
 tw.tween_property(line, "modulate:a", 0.0, duration)
 tw.chain().tween_callback(line.queue_free)

func _spawn_lightning_bolt(p0: Vector2, p1: Vector2, col: Color, width: float = 16.0, duration: float = 0.42, seed_val: int = 1) -> void:
 if _vfx_layer == null: return
 var rng := RandomNumberGenerator.new()
 rng.seed = seed_val
 var pts := PackedVector2Array()
 var segs: int = 9
 var dir: Vector2 = (p1 - p0).normalized()
 var perp := Vector2(-dir.y, dir.x)
 for i in range(segs + 1):
  var t: float = float(i) / float(segs)
  var base_pt: Vector2 = p0.lerp(p1, t)
  var jitter: float = 0.0 if (i == 0 or i == segs) else rng.randf_range(-42.0, 42.0)
  pts.append(base_pt + perp * jitter)
 var outer := Line2D.new()
 outer.points = pts
 outer.width = width * 2.1
 outer.default_color = Color(col.r, col.g, col.b, 0.55)
 outer.antialiased = true
 var mat := CanvasItemMaterial.new()
 mat.blend_mode = CanvasItemMaterial.BLEND_MODE_ADD
 outer.material = mat
 _vfx_layer.add_child(outer)
 var core := Line2D.new()
 core.points = pts
 core.width = width * 0.65
 core.default_color = Color(1.0, 0.98, 0.92, 1.0)
 core.antialiased = true
 core.material = mat
 _vfx_layer.add_child(core)
 var tw := create_tween().set_parallel(true)
 tw.tween_property(outer, "modulate:a", 0.0, duration)
 tw.tween_property(core, "modulate:a", 0.0, duration * 0.85)
 tw.chain().tween_callback(outer.queue_free)
 tw.chain().tween_callback(core.queue_free)

func _spawn_damage_num(pos: Vector2, value_text: String, col: Color = Color(1.0, 0.86, 0.35)) -> void:
 if _vfx_layer == null: return
 var lbl := Label.new()
 lbl.text = value_text
 lbl.position = pos - Vector2(90, 32)
 lbl.size = Vector2(180, 64)
 lbl.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
 lbl.mouse_filter = Control.MOUSE_FILTER_IGNORE
 lbl.add_theme_font_size_override("font_size", 52)
 lbl.add_theme_color_override("font_color", col)
 lbl.add_theme_color_override("font_outline_color", Color(0.08, 0.03, 0.02, 0.95))
 lbl.add_theme_constant_override("outline_size", 8)
 if _speaker_font != null: lbl.add_theme_font_override("font", _speaker_font)
 _vfx_layer.add_child(lbl)
 var tw := create_tween().set_parallel(true)
 tw.tween_property(lbl, "position:y", lbl.position.y - 95.0, 0.72).set_trans(Tween.TRANS_CUBIC).set_ease(Tween.EASE_OUT)
 tw.tween_property(lbl, "modulate:a", 0.0, 0.35).set_delay(0.42)
 tw.chain().tween_callback(lbl.queue_free)

func _spawn_sparks(center: Vector2, col: Color, count: int = 12, speed: float = 260.0) -> void:
 if _vfx_layer == null: return
 var mat := CanvasItemMaterial.new()
 mat.blend_mode = CanvasItemMaterial.BLEND_MODE_ADD
 for i in range(count):
  var angle: float = TAU * float(i) / float(count) + 0.17 * float(i % 3)
  var p := Polygon2D.new()
  p.polygon = PackedVector2Array([Vector2(-10, 0), Vector2(0, -5), Vector2(14, 0), Vector2(0, 5)])
  p.color = col
  p.position = center
  p.rotation = angle
  p.material = mat
  _vfx_layer.add_child(p)
  var dist: float = speed * (0.65 + 0.55 * float((i * 7) % 5) / 4.0)
  var tw := create_tween().set_parallel(true)
  tw.tween_property(p, "position", center + Vector2(cos(angle), sin(angle)) * dist, 0.45).set_trans(Tween.TRANS_QUAD).set_ease(Tween.EASE_OUT)
  tw.tween_property(p, "modulate:a", 0.0, 0.45)
  tw.chain().tween_callback(p.queue_free)

func _spawn_golden_barrier(center: Vector2, shatter: bool = false) -> void:
 if _vfx_layer == null: return
 var ring := Line2D.new()
 var pts := PackedVector2Array()
 var r: float = 175.0
 for i in range(7):
  var a: float = PI * 0.5 + TAU * float(i) / 6.0
  pts.append(center + Vector2(cos(a) * r * 0.72, sin(a) * r))
 ring.points = pts
 ring.width = 10.0
 ring.default_color = Color(1.0, 0.84, 0.35, 0.92)
 ring.antialiased = true
 var mat := CanvasItemMaterial.new()
 mat.blend_mode = CanvasItemMaterial.BLEND_MODE_ADD
 ring.material = mat
 _vfx_layer.add_child(ring)
 _spawn_glow_orb(center, 190.0, Color(1.0, 0.82, 0.32, 0.55), 0.42, 1.35)
 var tw := create_tween().set_parallel(true)
 tw.tween_property(ring, "modulate:a", 0.0, 0.45)
 tw.chain().tween_callback(ring.queue_free)
 if shatter:
  _spawn_sparks(center, Color(1.0, 0.85, 0.32, 0.95), 14, 340.0)
  _spawn_sparks(center, Color(0.45, 0.88, 1.0, 0.95), 10, 290.0)

func _play_combat_effect(effect_name: String) -> void:
 var opp_center := Vector2(1380, 440)
 if _opponent.visible:
  opp_center = _opponent.position + _opponent.size * 0.5
 var janus_center := Vector2(540, 460)
 match effect_name:
  "heavy_shake":
   _screen_shake(24.0, 0.42)
   _trigger_flash(Color(1.0, 0.95, 0.85, 0.28), 0.35)
  "sapphire_slash":
   _spawn_slash_arc(opp_center + Vector2(-210, -150), opp_center + Vector2(190, 140), Color(0.42, 0.88, 1.0, 0.95), 22.0, 0.35)
   _spawn_slash_arc(opp_center + Vector2(-170, 130), opp_center + Vector2(210, -120), Color(0.85, 0.97, 1.0, 0.92), 16.0, 0.32)
   _spawn_sparks(opp_center, Color(0.50, 0.90, 1.0, 0.95), 12, 260.0)
   _spawn_glow_orb(opp_center, 140.0, Color(0.35, 0.82, 1.0, 0.65), 0.36, 1.6)
   _screen_shake(14.0, 0.28)
   _trigger_flash(Color(0.75, 0.95, 1.0, 0.32), 0.32)
  "golden_barrier":
   _spawn_golden_barrier(opp_center + Vector2(-110, 0), false)
   _spawn_sparks(opp_center + Vector2(-120, 0), Color(0.45, 0.86, 1.0, 0.9), 8, 190.0)
   _screen_shake(8.0, 0.2)
  "golden_shatter":
   _spawn_slash_arc(opp_center + Vector2(-230, -170), opp_center + Vector2(210, 170), Color(0.48, 0.90, 1.0, 0.98), 26.0, 0.38)
   _spawn_golden_barrier(opp_center + Vector2(-80, 0), true)
   _screen_shake(22.0, 0.38)
   _trigger_flash(Color(0.85, 0.96, 1.0, 0.48), 0.45)
  "bond_burst":
   _spawn_glow_orb(janus_center, 220.0, Color(0.38, 0.84, 1.0, 0.78), 0.65, 2.8)
   _spawn_glow_orb(janus_center, 150.0, Color(1.0, 0.99, 0.92, 0.88), 0.55, 2.2)
   _spawn_sparks(janus_center, Color(0.58, 0.92, 1.0, 0.95), 18, 420.0)
   _screen_shake(16.0, 0.35)
   _trigger_flash(Color(0.82, 0.96, 1.0, 0.58), 0.55)
  "architect_cast":
   _spawn_golden_barrier(opp_center, false)
   _spawn_lightning_bolt(Vector2(620, 40), Vector2(540, 740), Color(1.0, 0.78, 0.28), 12.0, 0.48, 31)
   _spawn_lightning_bolt(Vector2(1320, 40), Vector2(1380, 740), Color(1.0, 0.42, 0.32), 12.0, 0.48, 47)
   _screen_shake(18.0, 0.40)
   _trigger_flash(Color(1.0, 0.84, 0.55, 0.38), 0.45)
  "architect_hit":
   _spawn_lightning_bolt(opp_center + Vector2(-80, -140), janus_center + Vector2(-40, 60), Color(1.0, 0.82, 0.32), 18.0, 0.46, 11)
   _spawn_lightning_bolt(opp_center + Vector2(-50, -80), janus_center + Vector2(60, -20), Color(1.0, 0.38, 0.28), 16.0, 0.46, 23)
   _spawn_lightning_bolt(opp_center + Vector2(-70, -180), janus_center + Vector2(10, 120), Color(0.52, 0.92, 1.0), 14.0, 0.46, 37)
   _spawn_glow_orb(janus_center, 180.0, Color(1.0, 0.52, 0.26, 0.85), 0.52, 2.2)
   _spawn_sparks(janus_center, Color(1.0, 0.68, 0.28, 0.95), 16, 360.0)
   _screen_shake(28.0, 0.48)
   _trigger_flash(Color(1.0, 0.42, 0.30, 0.58), 0.55)

func _apply_duel_stage(stage: String) -> void:
 if stage == "clear":
  _clear_duel()
  return
 _ensure_duel_fighters()
 if _duel_tween != null: _duel_tween.kill()
 _duel_active = true
 _duel_layer.show()
 _duel_janus_root.position = Vector2(540, 700)
 _duel_janus_root.rotation_degrees = 0.0
 _duel_janus_root.modulate = Color.WHITE
 _duel_architect_root.position = Vector2(1380, 750)
 _duel_architect_root.rotation_degrees = 0.0
 _duel_architect_root.modulate = Color.WHITE
 _play_spine_anim(_duel_janus_spine, "normal", true)
 _play_spine_anim(_duel_architect_spine, "idle_loop", true)
 _play_spine_anim(_duel_architect_spine, "_tracks/head_normal", true, "", 1)
 var j_hit := Vector2(540, 560)
 var a_hit := Vector2(1340, 440)
 _duel_tween = create_tween()
 if stage == "despair_counter":
  # Phase 1: Janus chibi lunges & strikes Architect's barrier, completely deflected.
  _duel_tween.tween_callback(func():
   _play_spine_anim(_duel_janus_spine, "attack", false, "normal")
   _spawn_slash_arc(a_hit + Vector2(-190, -110), a_hit + Vector2(80, 90), Color(0.48, 0.90, 1.0, 0.95), 18.0, 0.3)
   _spawn_golden_barrier(a_hit + Vector2(-130, 10), false)
   _spawn_damage_num(a_hit + Vector2(-90, -60), "0", Color(0.75, 0.85, 0.95))
   _screen_shake(8.0, 0.16)
  )
  _duel_tween.tween_property(_duel_janus_root, "position:x", 640.0, 0.12).set_trans(Tween.TRANS_QUAD).set_ease(Tween.EASE_OUT)
  _duel_tween.tween_property(_duel_janus_root, "position:x", 540.0, 0.18)
  _duel_tween.tween_interval(0.16)
  # Phase 2: Architect swings spear & unleashes official STS2 ending attack (lightning + fire burst).
  _duel_tween.tween_callback(func():
   sfx_requested.emit(ARCHITECT_ATTACK_SFX)
   _play_spine_anim(_duel_architect_spine, "attack", false, "idle_loop")
   _spawn_slash_arc(a_hit + Vector2(-40, -160), j_hit + Vector2(180, 40), Color(0.20, 0.78, 1.0, 0.92), 26.0, 0.42)
  )
  _duel_tween.tween_property(_duel_architect_root, "position:x", 1310.0, 0.18).set_trans(Tween.TRANS_CUBIC).set_ease(Tween.EASE_OUT)
  _duel_tween.tween_interval(0.28)
  _duel_tween.tween_callback(func():
   _play_spine_anim(_duel_janus_spine, "touch", false, "dead")
   _spawn_lightning_bolt(a_hit + Vector2(-110, -140), j_hit + Vector2(-30, 60), Color(1.0, 0.86, 0.35), 22.0, 0.55, 71)
   _spawn_lightning_bolt(a_hit + Vector2(-80, -80), j_hit + Vector2(50, 10), Color(0.32, 0.88, 1.0), 18.0, 0.55, 83)
   _spawn_lightning_bolt(Vector2(540, 30), j_hit + Vector2(0, 90), Color(1.0, 0.46, 0.24), 24.0, 0.55, 97)
   _spawn_glow_orb(j_hit, 220.0, Color(1.0, 0.55, 0.22, 0.90), 0.60, 2.3)
   _spawn_sparks(j_hit, Color(1.0, 0.72, 0.28, 0.98), 20, 420.0)
   _screen_shake(32.0, 0.55)
   _trigger_flash(Color(1.0, 0.82, 0.55, 0.72), 0.65)
  )
  _duel_tween.tween_property(_duel_janus_root, "position:x", 390.0, 0.26).set_trans(Tween.TRANS_EXPO).set_ease(Tween.EASE_OUT)
  _duel_tween.parallel().tween_property(_duel_janus_root, "rotation_degrees", -10.0, 0.24)
  _duel_tween.parallel().tween_property(_duel_architect_root, "position:x", 1380.0, 0.32)
 elif stage == "bond_climax":
  # Mirrors official TheArchitect.cs end-of-run clash: multi-hit player barrage -> Architect counter-burst.
  var nums: Array[String] = ["148", "264", "412", "635", "1299"]
  for i in range(nums.size()):
   var idx: int = i
   var is_last: bool = (idx == nums.size() - 1)
   _duel_tween.tween_callback(func():
    var anim: String = "attack_left" if (idx % 2 == 1) else "attack"
    _play_spine_anim(_duel_janus_spine, anim, false, "normal")
    _play_spine_anim(_duel_architect_spine, "hurt", false, "idle_loop")
    var dy: float = float((idx - 2) * 48)
    _spawn_slash_arc(a_hit + Vector2(-240, -140 + dy), a_hit + Vector2(180, 120 + dy), Color(0.45, 0.92, 1.0, 0.96), 24.0 if is_last else 18.0, 0.34)
    _spawn_sparks(a_hit + Vector2(0, dy * 0.5), Color(1.0, 0.88, 0.42, 0.95) if is_last else Color(0.48, 0.92, 1.0, 0.95), 18 if is_last else 10, 380.0 if is_last else 250.0)
    if idx == 2 or is_last:
     _spawn_golden_barrier(a_hit + Vector2(-90, 0), true)
    _spawn_damage_num(a_hit + Vector2(float((idx % 3 - 1) * 75), -90.0 + dy * 0.4), nums[idx], Color(1.0, 0.92, 0.42) if is_last else Color(0.72, 0.95, 1.0))
    _screen_shake(26.0 if is_last else 12.0, 0.35 if is_last else 0.16)
    if is_last:
     _spawn_glow_orb(a_hit, 280.0, Color(0.65, 0.95, 1.0, 0.92), 0.65, 2.8)
     _trigger_flash(Color(0.92, 0.98, 1.0, 0.82), 0.72)
   )
   _duel_tween.tween_property(_duel_janus_root, "position:x", 650.0 + float(idx * 18), 0.09)
   _duel_tween.parallel().tween_property(_duel_architect_root, "position:x", 1425.0 + float(idx * 8), 0.09)
   _duel_tween.tween_property(_duel_janus_root, "position:x", 560.0 + float(idx * 12), 0.11)
   _duel_tween.parallel().tween_property(_duel_architect_root, "position:x", 1390.0, 0.11)
  _duel_tween.tween_interval(0.32)
  # Architect's effortless absolute counterattack out of the smoke!
  _duel_tween.tween_callback(func():
   sfx_requested.emit(ARCHITECT_ATTACK_SFX)
   _play_spine_anim(_duel_architect_spine, "attack", false, "idle_loop")
  )
  _duel_tween.tween_interval(0.32)
  _duel_tween.tween_callback(func():
   _play_spine_anim(_duel_janus_spine, "touch", false, "dead")
   _spawn_lightning_bolt(a_hit + Vector2(-90, -150), j_hit, Color(1.0, 0.86, 0.36), 24.0, 0.6, 101)
   _spawn_lightning_bolt(Vector2(540, 20), j_hit + Vector2(0, 100), Color(0.38, 0.90, 1.0), 26.0, 0.6, 107)
   _spawn_glow_orb(j_hit, 260.0, Color(1.0, 0.78, 0.42, 0.92), 0.75, 2.6)
   _spawn_sparks(j_hit, Color(1.0, 0.82, 0.42, 0.98), 22, 460.0)
   _screen_shake(36.0, 0.65)
   _trigger_flash(Color(1.0, 0.98, 0.95, 0.95), 0.95)
  )
  _duel_tween.tween_property(_duel_janus_root, "position:x", 360.0, 0.28).set_trans(Tween.TRANS_EXPO).set_ease(Tween.EASE_OUT)
  _duel_tween.parallel().tween_property(_duel_janus_root, "rotation_degrees", -12.0, 0.26)
