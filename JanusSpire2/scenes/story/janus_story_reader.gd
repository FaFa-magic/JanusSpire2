extends Control
## Pure presentation: deliberately independent of combat, networking and saves.
signal closed
signal completed

const ART = "res://JanusSpire2/images/story/"
const VOICE = "res://JanusSpire2/audio/story/chapter01/"
const CHAPTER = "res://JanusSpire2/story/chapter01.json"
const PORTRAIT = "res://JanusSpire2/images/ui/battle_rewards/yanusi_painting.png"
const DESIGN = Vector2(1920, 1080)
const LANGUAGES = ["zhs", "eng", "jpn", "kor"]
const LANGUAGE_NAMES = ["简体中文", "English", "日本語", "한국어"]
const BODY_FONT = "res://fonts/jpn/NotoSansCJKjp-Medium.otf"
const SPEAKER_FONT = "res://fonts/jpn/NotoSansCJKjp-Bold.otf"
const COPY = {
 "zhs": {"hide":"隐藏", "auto":"自动", "history":"历史", "mute":"静音", "exit":"退出", "skip":"快进", "next":"点击继续 / Space", "narrator":"", "janus":"雅努斯", "commander":"指挥官", "back":"返回剧情", "replay":"重听", "history_title":"对话回顾", "exit_title":"退出剧情？", "exit_hint":"本章可随时从时间线重新阅读。", "cancel":"继续阅读", "return":"返回章节", "choice":"请选择你的回应"},
 "eng": {"hide":"Hide", "auto":"Auto", "history":"History", "mute":"Mute", "exit":"Exit", "skip":"Skip", "next":"Click / Space to continue", "narrator":"", "janus":"Janus", "commander":"Commander", "back":"Back to Story", "replay":"Replay", "history_title":"Dialogue History", "exit_title":"Leave the story?", "exit_hint":"You can read this chapter again from the timeline.", "cancel":"Keep Reading", "return":"Back to Chapter", "choice":"Choose your reply"},
 "jpn": {"hide":"非表示", "auto":"自動", "history":"履歴", "mute":"消音", "exit":"終了", "skip":"早送り", "next":"クリック / Space で次へ", "narrator":"", "janus":"ジェーナス", "commander":"指揮官", "back":"物語へ戻る", "replay":"再生", "history_title":"会話履歴", "exit_title":"物語を終了しますか？", "exit_hint":"この章はタイムラインから何度でも読めます。", "cancel":"読み続ける", "return":"章の詳細へ", "choice":"返事を選んでください"},
 "kor": {"hide":"숨기기", "auto":"자동", "history":"기록", "mute":"음소거", "exit":"나가기", "skip":"빨리 감기", "next":"클릭 / Space로 계속", "narrator":"", "janus":"제너스", "commander":"지휘관", "back":"스토리로 돌아가기", "replay":"다시 듣기", "history_title":"대화 기록", "exit_title":"스토리를 나갈까요?", "exit_hint":"타임라인에서 언제든 다시 읽을 수 있습니다.", "cancel":"계속 읽기", "return":"챕터로 돌아가기", "choice":"대답을 선택해 주세요"}
}

var _chapter: Dictionary = {}
var _chapter_id = "chapter01"
var _voice_root = VOICE
var _scene_key = ""
var _profile: Dictionary = {}
var _prop_keys: Array = []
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
var _props_group: HBoxContainer
var _curtain: ColorRect
var _fire_glow: TextureRect
var _background_material: ShaderMaterial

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
 _chapter_id = chapter_id if chapter_id in ["chapter01","chapter02"] else "chapter01"
 _scene_key = ""
 _profile = {}
 _prop_keys = []
 _cuddled = false
 _opponent.hide()
 _opponent_name.hide()
 _props_group.hide()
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
 if ResourceLoader.exists(BODY_FONT): _font = load(BODY_FONT)
 if ResourceLoader.exists(SPEAKER_FONT): _speaker_font = load(SPEAKER_FONT)
 if _font != null: _apply_font(self)
 if _speaker_font != null: _name.add_theme_font_override("font",_speaker_font)
 if _font != null:
  var popup_theme = Theme.new()
  popup_theme.set_font("font","PopupMenu",_font)
  popup_theme.set_font_size("font_size","PopupMenu",24)
  _language_selector.get_popup().theme = popup_theme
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

func _apply_font(node: Node) -> void:
 if node is Control:
  node.add_theme_font_override("font", _font)
  node.add_theme_font_override("normal_font", _font)
  node.add_theme_font_override("bold_font", _font)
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
 _opponent = _texture(_design,"",Rect2(1250,105,520,520))
 _opponent.stretch_mode = TextureRect.STRETCH_KEEP_ASPECT_CENTERED
 _opponent.hide()
 _opponent_name = _label(_design,"",Rect2(1250,75,520,38),25)
 _opponent_name.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
 _opponent_name.hide()
 _portrait = _control(_design, Rect2(_portrait_origin, Vector2(1312,1440)))
 _portrait.scale = Vector2(.90,.90)
 _body = _texture(_portrait, PORTRAIT, Rect2(0,0,1312,1440))
 _face = _texture(_portrait, "", Rect2(530,312,150,146))
 _props_group = HBoxContainer.new()
 _props_group.position = Vector2(1240,490)
 _props_group.add_theme_constant_override("separation",14)
 _props_group.mouse_filter = Control.MOUSE_FILTER_IGNORE
 _design.add_child(_props_group)
 _curtain = ColorRect.new()
 _curtain.size = DESIGN
 _curtain.color = Color(.008,.015,.025,.97)
 _curtain.mouse_filter = Control.MOUSE_FILTER_IGNORE
 _design.add_child(_curtain)
 _curtain.hide()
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
 var accent = ColorRect.new()
 accent.position = Vector2(0,0)
 accent.size = Vector2(5,70)
 accent.color = Color(.72,.88,.97)
 accent.mouse_filter = Control.MOUSE_FILTER_IGNORE
 _speaker_panel.add_child(accent)
 _name = _label(_speaker_panel,"",Rect2(26,6,318,58),36)
 _name.vertical_alignment = VERTICAL_ALIGNMENT_CENTER
 _name.add_theme_color_override("font_color",Color(.97,.985,1))
 _name.add_theme_color_override("font_shadow_color",Color.TRANSPARENT)
 _text = RichTextLabel.new()
 _text.position = Vector2(148,100)
 _text.size = Vector2(1624,196)
 _text.mouse_filter = Control.MOUSE_FILTER_IGNORE
 _text.bbcode_enabled = false
 _text.scroll_active = false
 _text.add_theme_font_size_override("normal_font_size",32)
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
 _design.position = (size - DESIGN * factor) * .5

func _position_toolbar() -> void:
 if _toolbar == null: return
 _toolbar.reset_size()
 _toolbar.position = Vector2(DESIGN.x-32-_toolbar.size.x,24)
 _title.size.x = minf(710,_toolbar.position.x-76)

func _refresh_buttons() -> void:
 for key in ["hide","auto","history","mute","skip","exit"]:
  var active = (key=="auto" and _auto) or (key=="skip" and _skip) or (key=="mute" and _muted) or (key=="hide" and _hidden)
  _buttons[key].text = ("✓ " if active else "")+_copy(key)
 _hint.text = _copy("choice") if _choosing else _copy("next")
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
 if line.has("scene"): _set_scene(str(line.scene))
 _elapsed = 0
 _typed = 0
 _text.text = _localized(line.text)
 _text.visible_characters = 0
 _name.text = _copy(line.speaker)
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
 if line.has("props"):
  _prop_keys = line.props.duplicate()
  _refresh_props()
 if line.get("effect","")=="lean":
  _portrait.position += Vector2(45,12)
  _portrait.rotation_degrees = -2
 if line.get("effect","")=="sway": _sway_time=1.5
 if line.get("effect","")=="cuddle":
  _cuddled=true
  _portrait.position=_portrait_origin+Vector2(80,135)
  _portrait.rotation_degrees=-7
 if line.get("effect","") in ["shake","attack"]:
  _shake = create_tween()
  for offset in [Vector2(-12,2),Vector2(12,-2),Vector2(-7,1),Vector2(7,0),Vector2.ZERO]:
   _shake.tween_property(_portrait,"position",_portrait_origin+offset,.055)
 if line.get("effect","") in ["flash","attack"]:
  if _fade != null: _fade.kill()
  _flash.color.a = .65
  _fade = create_tween()
  _fade.tween_property(_flash,"color:a",0,.6)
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
  _portrait_origin=Vector2(_profile.origin[0],_profile.origin[1])
  _portrait.scale=Vector2(_profile["size"][0],_profile["size"][1])/_body.size*float(_profile.scale)
 _background.texture=load(str(scene.background))
 _background_material.set_shader_parameter("lighten",scene.get("lighten",false))
 _curtain.visible=scene.get("blackout",false)
 _fire_glow.visible=scene.get("lighten",false)
 _transition=.42
 _background.modulate.a=.1
 _props_group.position=Vector2(1240,490) if key=="battle" else Vector2(1280,410)
 _prop_keys=[]
 _refresh_props()
 if key!="battle": _set_opponent("none")

func _set_opponent(state: String) -> void:
 if _opponent_tween!=null: _opponent_tween.kill()
 if state=="none":
  _opponent.hide()
  _opponent_name.hide()
  return
 var data: Dictionary = _chapter.get("opponent",{})
 if data.is_empty(): return
 _opponent.texture=load(str(data.texture))
 _opponent_name.text=_localized(data.label)
 _opponent.show()
 _opponent_name.visible=not _hidden
 _opponent.modulate=Color.WHITE
 _opponent.position=Vector2(1250,105)
 if state=="hurt":
  _opponent_tween=create_tween()
  _opponent_tween.tween_property(_opponent,"position:x",1265,.07)
  _opponent_tween.tween_property(_opponent,"position:x",1235,.07)
  _opponent_tween.tween_property(_opponent,"position:x",1250,.1)
 elif state=="defeated":
  _opponent_name.hide()
  _opponent_tween=create_tween()
  _opponent_tween.tween_property(_opponent,"modulate:a",0,1.1)
  _opponent_tween.tween_callback(_opponent.hide)

func _refresh_props() -> void:
 if _props_group==null: return
 for child in _props_group.get_children():
  _props_group.remove_child(child)
  child.queue_free()
 var catalogue: Dictionary=_chapter.get("props",{})
 for key in _prop_keys.slice(0,3):
  if not catalogue.has(key):continue
  var data: Dictionary=catalogue[key]
  var panel=Panel.new()
  panel.custom_minimum_size=Vector2(178,220)
  panel.mouse_filter=Control.MOUSE_FILTER_IGNORE
  panel.add_theme_stylebox_override("panel",_style(Color(.025,.055,.085,.90),Color(.7,.82,.88,.6)))
  _props_group.add_child(panel)
  var picture=_texture(panel,str(data.texture),Rect2(10,10,158,145))
  picture.stretch_mode=TextureRect.STRETCH_KEEP_ASPECT_CENTERED
  var label=_label(panel,_localized(data.label),Rect2(8,160,162,54),22)
  label.horizontal_alignment=HORIZONTAL_ALIGNMENT_CENTER
  label.vertical_alignment=VERTICAL_ALIGNMENT_CENTER
  label.autowrap_mode=TextServer.AUTOWRAP_WORD_SMART
 if _font!=null:_apply_font(_props_group)
 _props_group.visible=not _hidden and not _prop_keys.is_empty()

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
 if _history_open or _confirm_open or _hidden or _finished: return
 _elapsed+=delta
 _typed+=delta*(48.0 if _language=="eng" else 32.0)
 var count = _text.get_total_character_count()
 _text.visible_characters = mini(count,int(_typed))
 if _choosing:
  if _text.visible_characters>=count: _choices.show()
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
 var count = _text.get_total_character_count()
 if _text.visible_characters<count:
  _typed = count
  _text.visible_characters = count
  if _choosing: _choices.show()
 elif not _choosing: _show_line(_index+1)

func _on_surface_input(event: InputEvent) -> void:
 if event is InputEventMouseButton and event.button_index==MOUSE_BUTTON_LEFT and event.pressed:
  accept_event()
  advance()

func _input(event: InputEvent) -> void:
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
   advance()

func _toggle_hidden() -> void:
 if _history_open or _confirm_open or _finished: return
 _hidden = not _hidden
 _dialogue.visible = not _hidden
 _title.visible = not _hidden
 _toolbar.visible = not _hidden
 _props_group.visible = not _hidden and not _prop_keys.is_empty()
 _opponent_name.visible = not _hidden and _opponent.visible
 _choices.visible = not _hidden and _choosing and _text.visible_characters>=_text.get_total_character_count()
 _refresh_buttons()

func _toggle_auto() -> void:
 _auto = not _auto
 _skip = false
 _refresh_buttons()

func _toggle_skip() -> void:
 if _choosing: return
 _skip = not _skip
 _auto = false
 _refresh_buttons()

func _toggle_mute() -> void:
 _muted = not _muted
 # Muting keeps the voice clock running; auto mode retains the same cadence.
 _voice.volume_db = -80 if _muted else -2
 _replay.volume_db = -80 if _muted else -2
 _refresh_buttons()

func _set_language(language: String) -> void:
 if not COPY.has(language) or _closing: return
 _language = language
 _title.text = _localized(_chapter.title)
 _text.text = _localized(_lines[_index].text)
 _name.text = _copy(_lines[_index].speaker)
 _typed = _text.get_total_character_count()
 _text.visible_characters = int(_typed)
 if _choosing:
  for i in _choices.get_child_count(): _choices.get_child(i).text = _localized(_lines[_index].choices[i])
 _opponent_name.text = _localized(_chapter.get("opponent",{}).get("label",{}))
 _refresh_props()
 _refresh_buttons()

func _open_history() -> void:
 if _history_open or _finished: return
 _history_open = true
 _voice.stream_paused = true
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
  speaker.add_theme_color_override("font_color",Color(.49,.85,1))
  heading.add_child(speaker)
  if line.has("voice"): _button(heading,_copy("replay"),_play_voice.bind(_replay,line),Vector2(112,44))
  var body = Label.new()
  body.text = _localized(line.text)
  body.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
  body.size_flags_horizontal = Control.SIZE_EXPAND_FILL
  body.add_theme_font_size_override("font_size",28)
  column.add_child(body)
 if _font != null: _apply_font(_history_panel)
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
 get_viewport().gui_release_focus()

func _ask_exit() -> void:
 if _finished:
  close_reader()
  return
 _confirm_open = true
 _voice.stream_paused = true
 _confirm.show()
 _confirm.get_node("Cancel").grab_focus()

func _cancel_exit() -> void:
 _confirm_open = false
 _confirm.hide()
 _voice.stream_paused = false
 get_viewport().gui_release_focus()

func _complete_chapter() -> void:
 if _finished or _closing: return
 _finished = true
 completed.emit()
 close_reader()

func close_reader() -> void:
 if _closing: return
 _closing = true
 _voice.stop()
 _replay.stop()
 hide()
 closed.emit()
 queue_free()

func _exit_tree() -> void:
 if is_instance_valid(_voice): _voice.stop()
 if is_instance_valid(_replay): _replay.stop()
 if _shake != null: _shake.kill()
 if _fade != null: _fade.kill()
 if _opponent_tween != null: _opponent_tween.kill()
