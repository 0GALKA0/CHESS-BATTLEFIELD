extends Node3D

const Rules = preload("res://Scripts/chess_rules.gd")
const PieceMotion = preload("res://Scripts/piece_motion.gd")
const VALUES = {1:100,2:320,3:330,4:500,5:900,6:20000}
var game
var selected := -1
var legal:Array[Dictionary]=[]
var piece_nodes:Array[Node3D]=[]
var piece_by_square:Dictionary={}
var hint_nodes:Array[MeshInstance3D]=[]
var move_in_progress := false
var board_root:Node3D
var arena_root:Node3D
var tile_nodes:Array[MeshInstance3D]=[]
var world_env:WorldEnvironment
var camera:Camera3D
var status_label:Label
var moves_label:Label
var ai_enabled := true
var ai_depth := 2
var thinking := false
var move_text:Array[String]=[]
var arena := 0
var dragging := false
var last_pointer := Vector2.ZERO

func _ready():
    game=Rules.new()
    _build_world()
    _build_ui()
    _refresh()

func _mat(color:Color, metallic:=0.0, rough:=0.45) -> StandardMaterial3D:
    var m=StandardMaterial3D.new(); m.albedo_color=color; m.metallic=metallic; m.roughness=rough
    return m

func _build_world():
    world_env=WorldEnvironment.new(); var e=Environment.new()
    e.background_mode=Environment.BG_COLOR; e.background_color=Color("#080d19")
    e.ambient_light_source=Environment.AMBIENT_SOURCE_COLOR; e.ambient_light_color=Color("#52617c"); e.ambient_light_energy=0.65
    world_env.environment=e; add_child(world_env)
    var light=DirectionalLight3D.new(); light.rotation_degrees=Vector3(-48,-35,0); light.light_energy=1.6; light.shadow_enabled=true; add_child(light)
    camera=Camera3D.new(); camera.position=Vector3(0,9.5,10.5); camera.rotation_degrees=Vector3(-39,0,0); camera.current=true; add_child(camera)
    board_root=Node3D.new(); add_child(board_root)
    var base=MeshInstance3D.new(); var cube=BoxMesh.new(); cube.size=Vector3(8.35,0.35,8.35); base.mesh=cube; base.position.y=-0.25; base.material_override=_mat(Color("#171d2c"),0.7); board_root.add_child(base)
    for y in 8:
        for x in 8:
            var tile=MeshInstance3D.new(); var mesh=BoxMesh.new(); mesh.size=Vector3(0.99,0.12,0.99); tile.mesh=mesh
            tile.position=Vector3(x-3.5,0,y-3.5)
            tile.material_override=_mat(Color("#b8aa91") if (x+y)%2==0 else Color("#30394c"),0.25)
            tile_nodes.append(tile)
            tile.name="Tile_%d"% (y*8+x); board_root.add_child(tile)
            var area=Area3D.new(); var shape=CollisionShape3D.new(); var box=BoxShape3D.new(); box.size=Vector3(0.98,0.2,0.98); shape.shape=box; area.add_child(shape); area.position=tile.position; area.set_meta("square",y*8+x); board_root.add_child(area)
    _arena_decor()

func _arena_decor():
    if is_instance_valid(arena_root):
        arena_root.queue_free()
    arena_root=Node3D.new()
    board_root.add_child(arena_root)
    var palettes=[
        [Color("#b8aa91"),Color("#30394c"),Color("#080d19"),Color("#56647a")],
        [Color("#505568"),Color("#171c2b"),Color("#05060d"),Color("#202a3d")],
        [Color("#dce8f0"),Color("#8298ad"),Color("#101b2c"),Color("#8da2bd")]
    ]
    for i in tile_nodes.size():
        tile_nodes[i].material_override=_mat(palettes[arena][0] if (i/8+i%8)%2==0 else palettes[arena][1],0.28)
    if is_instance_valid(world_env):
        world_env.environment.background_color=palettes[arena][2]
    for i in 4:
        var pillar=MeshInstance3D.new(); var mesh=CylinderMesh.new(); mesh.top_radius=0.24; mesh.bottom_radius=0.34; mesh.height=3.0
        pillar.mesh=mesh; pillar.position=Vector3([-4.4,4.4,-4.4,4.4][i],1.2,[-4.4,-4.4,4.4,4.4][i])
        pillar.material_override=_mat(palettes[arena][3],0.65)
        arena_root.add_child(pillar)

func _piece_mesh(kind:int, white:bool) -> Node3D:
    # Each chess role is represented by a stylized humanoid combatant.
    var root=Node3D.new()
    root.set_script(PieceMotion)
    root.set("piece_kind",kind)
    root.set("is_white",white)
    var armor=_mat(Color("#e9dfc9") if white else Color("#202638"),0.62,0.28)
    var trim=_mat(Color("#d4ad63") if white else Color("#a92e3c"),0.82,0.2)
    var dark=_mat(Color("#665b50") if white else Color("#090d16"),0.35,0.4)
    var skin=_mat(Color("#c99b79") if white else Color("#805d54"),0.05,0.65)
    var steel=_mat(Color("#cbd3df") if white else Color("#711f32"),0.9,0.18)
    match kind:
        1: # Pawn — light infantry swordsman
            _add_humanoid(root,armor,trim,dark,skin,0.0,0.0)
            _add_sword(root,trim,Vector3(0.38,0.73,0.0),0.18)
            _add_box(root,Vector3(0.34,0.48,0.10),Vector3(-0.02,0.72,0.22),dark) # short cape
        2: # Knight — mounted cavalry, rider and warhorse
            _add_box(root,Vector3(0.86,0.48,0.42),Vector3(0.0,0.66,0.0),armor)
            _add_sphere(root,0.24,0.83,armor)
            _add_box(root,Vector3(0.28,0.24,0.25),Vector3(0.42,0.88,0.0),armor)
            _add_box(root,Vector3(0.22,0.18,0.16),Vector3(0.53,0.77,0.0),dark)
            for x in [-0.28,0.28]:
                for z in [-0.15,0.15]:
                    _add_capsule(root,0.075,0.43,Vector3(x,0.28,z),armor)
            _add_capsule(root,0.075,0.42,Vector3(-0.03,1.15,0.0),armor)
            _add_humanoid(root,armor,trim,dark,skin,0.82,0.0)
            _add_sword(root,steel,Vector3(0.43,1.54,0.0),-0.42)
            _add_box(root,Vector3(0.28,0.42,0.07),Vector3(-0.05,1.22,0.25),trim)
            _add_box(root,Vector3(0.10,0.22,0.08),Vector3(0.38,1.08,-0.10),trim)
        3: # Bishop — sniper warrior with long rifle and scope
            _add_humanoid(root,armor,trim,dark,skin,0.0,0.0)
            _add_box(root,Vector3(0.82,0.11,0.12),Vector3(0.38,0.86,0.0),steel)
            _add_cylinder(root,0.055,0.055,0.24,trim,0.98)
            _add_box(root,Vector3(0.20,0.16,0.18),Vector3(0.18,0.75,0.0),dark)
            _add_box(root,Vector3(0.12,0.28,0.12),Vector3(-0.02,1.17,0.0),trim)
        4: # Rook — heavily armored shield guardian
            _add_humanoid(root,armor,trim,dark,skin,0.0,0.0)
            _add_box(root,Vector3(0.52,0.62,0.16),Vector3(0.48,0.72,0.0),steel)
            _add_box(root,Vector3(0.36,0.44,0.08),Vector3(0.48,0.73,-0.02),trim)
            _add_sword(root,steel,Vector3(-0.42,0.72,0.0),0.1)
            _add_box(root,Vector3(0.58,0.24,0.12),Vector3(0.0,1.12,0.0),trim)
        5: # Queen — legendary champion, unmistakably elite knight
            _add_humanoid(root,armor,trim,dark,skin,0.0,0.0)
            _add_box(root,Vector3(0.56,0.66,0.12),Vector3(-0.02,0.73,0.22),dark)
            _add_box(root,Vector3(0.42,0.58,0.08),Vector3(-0.02,0.74,0.29),trim)
            _add_sword(root,steel,Vector3(0.48,0.83,0.0),-0.28,0.95)
            _add_box(root,Vector3(0.34,0.12,0.12),Vector3(0.0,1.55,0.0),trim)
            _add_box(root,Vector3(0.10,0.30,0.10),Vector3(0.0,1.72,0.0),trim)
            for x in [-0.16,0.16]:
                _add_sphere(root,0.06,1.68,steel)
            _add_box(root,Vector3(0.62,0.18,0.10),Vector3(0.0,1.35,0.0),steel)
        6: # King — opulent sovereign in ceremonial battle armor
            var royal_head=_add_humanoid(root,armor,trim,dark,skin,0.0,0.0)
            royal_head.name="RoyalHead"
            # Broad royal mantle and layered, jewel-trimmed breastplate.
            _add_box(root,Vector3(0.64,0.70,0.16),Vector3(0.0,0.78,0.23),dark)
            _add_box(root,Vector3(0.52,0.58,0.09),Vector3(0.0,0.80,0.32),trim)
            _add_box(root,Vector3(0.42,0.48,0.06),Vector3(0.0,0.82,0.38),armor)
            _add_box(root,Vector3(0.18,0.34,0.08),Vector3(0.0,0.82,0.43),steel)
            for x in [-0.31,0.31]:
                _add_sphere(root,0.12,1.02,trim)
            # Long royal cloak with a gold border.
            _add_box(root,Vector3(0.62,0.92,0.10),Vector3(0.0,0.78,-0.22),dark)
            _add_box(root,Vector3(0.07,0.88,0.035),Vector3(-0.27,0.78,-0.16),trim)
            _add_box(root,Vector3(0.07,0.88,0.035),Vector3(0.27,0.78,-0.16),trim)
            # Tall crown, set with a central jewel and raised points.
            _add_box(royal_head,Vector3(0.34,0.10,0.28),Vector3(0.0,0.15,0.0),trim)
            _add_box(royal_head,Vector3(0.08,0.23,0.08),Vector3(0.0,0.28,0.0),trim)
            for x in [-0.13,0.13]:
                _add_box(royal_head,Vector3(0.055,0.18,0.07),Vector3(x,0.24,0.0),trim)
            _add_sphere(royal_head,0.055,0.20,steel)
            # Royal sword with a broad crossguard and jeweled pommel.
            _add_sword(root,steel,Vector3(0.49,0.84,0.0),-0.12,0.92)
            _add_box(root,Vector3(0.32,0.07,0.10),Vector3(0.49,0.43,0.0),trim)
            _add_sphere(root,0.075,0.34,trim)
    return root

func _add_humanoid(root,armor,trim,dark,skin,offset_y:float=0.0,unused:float=0.0):
    _add_capsule(root,0.13,0.40,Vector3(0.0,0.82+offset_y,0.0),armor)
    _add_box(root,Vector3(0.36,0.38,0.23),Vector3(0.0,0.92+offset_y,0.0),armor)
    _add_box(root,Vector3(0.40,0.12,0.25),Vector3(0.0,0.76+offset_y,0.0),trim)
    var head=Node3D.new()
    head.position=Vector3(0.0,1.22+offset_y,0.0)
    root.add_child(head)
    _add_sphere(head,0.14,0.0,skin)
    _add_box(head,Vector3(0.27,0.18,0.24),Vector3(0.0,0.03,0.0),armor)
    _add_box(head,Vector3(0.20,0.08,0.20),Vector3(0.0,0.15,0.0),trim)
    for x in [-0.23,0.23]:
        _add_capsule(root,0.075,0.40,Vector3(x,0.91+offset_y,0.0),armor)
        _add_sphere(root,0.075,0.70+offset_y,skin)
    for x in [-0.11,0.11]:
        _add_capsule(root,0.085,0.42,Vector3(x,0.30+offset_y,0.0),dark)
        _add_box(root,Vector3(0.17,0.10,0.28),Vector3(x,0.08+offset_y,0.04),trim)
    _add_box(root,Vector3(0.18,0.10,0.28),Vector3(0.0,1.03+offset_y,0.16),trim)
    return head

func _add_capsule(root,radius:float,height:float,pos:Vector3,mat):
    var n=MeshInstance3D.new()
    var mesh=CapsuleMesh.new()
    mesh.radius=radius
    mesh.height=height
    n.mesh=mesh
    n.position=pos
    n.material_override=mat
    root.add_child(n)

func _add_sword(root,mat,pos:Vector3,angle:float=0.0,length:float=0.7):
    _add_box(root,Vector3(0.065,length,0.045),pos,mat)
    var guard=MeshInstance3D.new()
    var mesh=BoxMesh.new()
    mesh.size=Vector3(0.25,0.055,0.07)
    guard.mesh=mesh
    guard.position=pos+Vector3(0,-length*0.42,0)
    guard.rotation.z=angle
    guard.material_override=mat
    root.add_child(guard)

func _add_cylinder(root,r1,r2,h,mat,y):
    var n=MeshInstance3D.new(); var m=CylinderMesh.new(); m.top_radius=r1; m.bottom_radius=r2; m.height=h; n.mesh=m; n.position.y=y; n.material_override=mat; root.add_child(n)

func _add_sphere(root,r,y,mat):
    var n=MeshInstance3D.new(); var m=SphereMesh.new(); m.radius=r; m.height=r*2; n.mesh=m; n.position.y=y; n.material_override=mat; root.add_child(n)

func _add_box(root,size,pos,mat):
    var n=MeshInstance3D.new(); var m=BoxMesh.new(); m.size=size; n.mesh=m; n.position=pos; n.material_override=mat; root.add_child(n)

func _build_ui():
    var layer=CanvasLayer.new(); add_child(layer)
    var panel=PanelContainer.new(); panel.position=Vector2(16,16); panel.size=Vector2(688,150); layer.add_child(panel)
    var vb=VBoxContainer.new(); panel.add_child(vb)
    var title=Label.new(); title.text="CHESS: BATTLEFIELD"; title.horizontal_alignment=HORIZONTAL_ALIGNMENT_CENTER; title.add_theme_font_size_override("font_size",26); vb.add_child(title)
    status_label=Label.new(); status_label.horizontal_alignment=HORIZONTAL_ALIGNMENT_CENTER; status_label.add_theme_font_size_override("font_size",20); vb.add_child(status_label)
    var row=HBoxContainer.new(); row.alignment=BoxContainer.ALIGNMENT_CENTER; vb.add_child(row)
    _button(row,"НОВАЯ ПАРТИЯ",func(): _new_game())
    _button(row,"ИИ: ВКЛ/ВЫКЛ",func(): ai_enabled=not ai_enabled; _refresh())
    _button(row,"АРЕНА",func(): arena=(arena+1)%3; _arena_decor())
    moves_label=Label.new(); moves_label.position=Vector2(18,1120); moves_label.size=Vector2(684,120); moves_label.autowrap_mode=TextServer.AUTOWRAP_WORD_SMART; layer.add_child(moves_label)

func _button(parent,text_value,callback):
    var b=Button.new(); b.text=text_value; b.custom_minimum_size=Vector2(190,48); b.pressed.connect(callback); parent.add_child(b)

func _refresh():
    for n in piece_nodes:
        if is_instance_valid(n): n.queue_free()
    for hint in hint_nodes:
        if is_instance_valid(hint): hint.queue_free()
    hint_nodes.clear()
    piece_nodes.clear()
    piece_by_square.clear()
    for i in 64:
        var p=game.board[i]
        if p==0: continue
        var node=_piece_mesh(absi(p),p>0); node.position=Vector3(i%8-3.5,0.12,i/8-3.5); board_root.add_child(node); piece_nodes.append(node); piece_by_square[i]=node
    if selected>=0:
        var ring=MeshInstance3D.new()
        var ring_mesh=BoxMesh.new(); ring_mesh.size=Vector3(0.94,0.035,0.94)
        ring.mesh=ring_mesh; ring.position=Vector3(selected%8-3.5,0.085,selected/8-3.5)
        ring.material_override=_mat(Color("#d8ad5e"),0.35,0.3)
        board_root.add_child(ring); hint_nodes.append(ring)
        for option in legal:
            var marker=MeshInstance3D.new()
            var marker_mesh=SphereMesh.new(); marker_mesh.radius=0.105; marker_mesh.height=0.21
            marker.mesh=marker_mesh; marker.position=Vector3(option.to%8-3.5,0.18,option.to/8-3.5)
            marker.material_override=_mat(Color("#e4bd70"),0.2,0.25)
            board_root.add_child(marker); hint_nodes.append(marker)
    status_label.text=game.result_text() + ("  •  ИИ думает" if thinking else "")
    moves_label.text="ХОДЫ\n" + ", ".join(PackedStringArray(move_text.slice(maxi(0,move_text.size()-12),move_text.size())))

func _new_game():
    game.reset(); selected=-1; legal.clear(); move_text.clear(); thinking=false; _refresh()

func _unhandled_input(event):
    if event is InputEventScreenTouch:
        if event.pressed: _pick(event.position)
    elif event is InputEventMouseButton and event.pressed and event.button_index==MOUSE_BUTTON_LEFT:
        _pick(event.position)
    elif event is InputEventMouseMotion and Input.is_mouse_button_pressed(MOUSE_BUTTON_RIGHT):
        camera.rotate_y(-event.relative.x*0.006)
        camera.rotate_object_local(Vector3.RIGHT,-event.relative.y*0.004)

func _pick(pos:Vector2):
    if thinking or move_in_progress or (ai_enabled and not game.white_to_move): return
    var from=camera.project_ray_origin(pos); var dir=camera.project_ray_normal(pos)
    var query=PhysicsRayQueryParameters3D.create(from,from+dir*100.0)
    query.collide_with_areas=true
    var hit=get_world_3d().direct_space_state.intersect_ray(query)
    if hit.is_empty(): return
    var node=hit.collider
    while node != null and not node.has_meta("square"): node=node.get_parent()
    if node==null: return
    var sq=int(node.get_meta("square")); var p=game.board[sq]
    if selected>=0:
        for m in legal:
            if m.to==sq:
                _play_move(m); return
    if p!=0 and side_of(p)==(1 if game.white_to_move else -1):
        selected=sq; legal=game.legal_from(sq); _refresh()
    else:
        selected=-1; legal.clear(); _refresh()

func _play_move(m:Dictionary):
    if move_in_progress: return
    move_in_progress=true
    var mover=game.board[m.from]; var target=game.board[m.to]
    await _animate_piece_move(m,absi(mover),target!=0)
    game.make_move(m)
    move_text.append(("Белые: " if mover>0 else "Чёрные: ")+_san_stub(m))
    selected=-1; legal.clear(); move_in_progress=false; _refresh()
    if game.result_text().begins_with("МАТ"):
        await _play_checkmate_scene(m.from,m.to)
        return
    if game.result_text().begins_with("ПАТ"):
        await _play_stalemate_scene()
        return
    if game.in_check(game.white_to_move):
        await _play_check_scene()
    if ai_enabled and not game.white_to_move:
        _ai_turn()

func _animate_piece_move(m:Dictionary,kind:int,capture:bool):
    var from_sq:int=m.from; var to_sq:int=m.to
    var finish=Vector3(to_sq%8-3.5,0.12,to_sq/8-3.5)
    var attacker:Node3D=piece_by_square.get(from_sq)
    var capture_sq=to_sq
    if kind==1 and game.ep_square==to_sq and game.board[to_sq]==0:
        capture_sq=to_sq+8 if mover_side(from_sq) else to_sq-8
    var defender:Node3D=piece_by_square.get(capture_sq)
    if capture and is_instance_valid(attacker) and attacker is PieceMotion:
        var attack_tween=attacker.play_attack(finish,0.48 if kind==3 else 0.42)
        if kind==3:
            await get_tree().create_timer(0.38).timeout
            _sniper_fx(from_sq,to_sq)
        await attack_tween.finished
        if is_instance_valid(defender):
            _shatter_piece(defender,Vector3(capture_sq%8-3.5,0.42,capture_sq/8-3.5))
        _capture_fx(Vector3(finish.x,0.3,finish.z),kind)
    elif is_instance_valid(attacker):
        var move=create_tween()
        move.set_trans(Tween.TRANS_QUAD)
        move.set_ease(Tween.EASE_IN_OUT)
        move.tween_property(attacker,"position",finish+Vector3(0,0.24,0),0.16)
        move.tween_property(attacker,"position",finish,0.18)
        await move.finished
    if kind==6 and abs(to_sq-from_sq)==2:
        var row=7 if mover_side(from_sq) else 0
        var rook_from=(row*8+7) if to_sq>from_sq else (row*8)
        var rook_to=(row*8+5) if to_sq>from_sq else (row*8+3)
        var rook_node:Node3D=piece_by_square.get(rook_from)
        if is_instance_valid(rook_node):
            var rook_tween=create_tween()
            rook_tween.tween_property(rook_node,"position",Vector3(rook_to%8-3.5,0.12,rook_to/8-3.5),0.28)
            await rook_tween.finished

func mover_side(from_sq:int) -> bool:
    return game.board[from_sq]>0

func _san_stub(m):
    return "abcdefgh"[m.from%8]+str(8-int(m.from/8))+"–"+"abcdefgh"[m.to%8]+str(8-int(m.to/8))

func _ai_turn():
    if move_in_progress: return
    thinking=true; _refresh()
    await get_tree().create_timer(0.15).timeout
    var best= _find_best_move(game,ai_depth)
    thinking=false
    if not best.is_empty():
        move_in_progress=true
        var mover=game.board[best.from]
        await _animate_piece_move(best,absi(mover),game.board[best.to]!=0)
        game.make_move(best); move_text.append("Чёрные: "+_san_stub(best))
        move_in_progress=false
    _refresh()
    if game.result_text().begins_with("МАТ"):
        await _play_checkmate_scene(best.from,best.to)
    elif game.result_text().begins_with("ПАТ"):
        await _play_stalemate_scene()
    elif game.in_check(game.white_to_move):
        await _play_check_scene()

func _play_check_scene():
    # The threatened monarch visibly catches the incoming danger on his guard.
    var king_sq=game.king_square(game.white_to_move)
    var king_node:Node3D=piece_by_square.get(king_sq)
    if is_instance_valid(king_node) and king_node is PieceMotion:
        var block=king_node.play_check_block()
        await block.finished

func _play_stalemate_scene():
    # A draw by stalemate is staged as a ring of enemy units closing around the king.
    var king_sq=game.king_square(game.white_to_move)
    var king_node:Node3D=piece_by_square.get(king_sq)
    if not is_instance_valid(king_node):
        return
    var origin=Vector3(king_sq%8-3.5,0.12,king_sq/8-3.5)
    var guards:Array[Node3D]=[]
    for sq in 64:
        var p=game.board[sq]
        if p!=0 and side_of(p)!=side_of(game.board[king_sq]) and absi(p)!=6:
            var dx=absf(float(sq%8-king_sq%8))
            var dy=absf(float(sq/8-king_sq/8))
            if maxf(dx,dy)<=2.0:
                var guard:Node3D=piece_by_square.get(sq)
                if is_instance_valid(guard):
                    guards.append(guard)
    var tween=create_tween()
    tween.set_parallel(true)
    for guard in guards:
        var toward=(origin-guard.position).normalized()
        tween.tween_property(guard,"position",guard.position+toward*0.10,0.42)
    tween.tween_property(king_node,"rotation:y",king_node.rotation.y+0.28,0.42)
    await tween.finished
    status_label.text="ПАТ — КОРОЛЬ ОКРУЖЁН. НИЧЬЯ"

func _play_checkmate_scene(winner_from:int,winner_to:int):
    status_label.text=game.result_text()
    var losing_king_sq=game.king_square(game.white_to_move)
    var king_node:Node3D=piece_by_square.get(losing_king_sq)
    var winner_node:Node3D=piece_by_square.get(winner_to)
    if is_instance_valid(king_node) and king_node is PieceMotion:
        # A detached crowned head arcs away as the monarch falls.
        var head=king_node.get_node_or_null("RoyalHead")
        if is_instance_valid(head):
            var detached=MeshInstance3D.new()
            var head_mesh=SphereMesh.new()
            head_mesh.radius=0.15
            head_mesh.height=0.30
            detached.mesh=head_mesh
            detached.material_override=_mat(Color("#e9dfc9") if king_node.get("is_white") else Color("#202638"),0.55,0.25)
            detached.position=head.global_position
            board_root.add_child(detached)
            var crown=MeshInstance3D.new()
            var crown_mesh=BoxMesh.new()
            crown_mesh.size=Vector3(0.34,0.09,0.27)
            crown.mesh=crown_mesh
            crown.position=detached.position+Vector3(0,0.16,0)
            crown.material_override=_mat(Color("#d4ad63") if king_node.get("is_white") else Color("#a92e3c"),0.85,0.18)
            board_root.add_child(crown)
            head.visible=false
            var sever=create_tween()
            sever.set_trans(Tween.TRANS_CUBIC)
            sever.set_ease(Tween.EASE_OUT)
            sever.tween_property(detached,"position",detached.position+Vector3(0.42,0.70,0.12),0.38)
            sever.parallel().tween_property(detached,"rotation",Vector3(3.2,0.8,2.4),0.38)
            sever.parallel().tween_property(crown,"position",crown.position+Vector3(0.50,0.95,0.10),0.42)
            sever.parallel().tween_property(crown,"rotation",Vector3(2.4,0.4,2.0),0.42)
            await sever.finished
        var fall=king_node.play_checkmate_fall()
        await fall.finished
    if is_instance_valid(winner_node) and winner_node is PieceMotion:
        var victory=winner_node.play_victory_pose()
        await victory.finished

func _find_best_move(pos,depth:int) -> Dictionary:
    var moves=pos.legal_moves()
    if moves.is_empty(): return {}
    var best=moves[0]; var best_score=-INF
    for m in moves:
        var c=pos.clone(); c.make_move(m)
        var score=-_minimax(c,depth-1,-INF,INF)
        if score>best_score: best_score=score; best=m
    return best

func _minimax(pos,depth:int,alpha:float,beta:float) -> float:
    var moves=pos.legal_moves()
    if depth<=0 or moves.is_empty(): return _evaluate(pos)
    var best=-INF
    for m in moves:
        var c=pos.clone(); c.make_move(m)
        var score=-_minimax(c,depth-1,-beta,-alpha)
        best=maxf(best,score); alpha=maxf(alpha,score)
        if alpha>=beta: break
    return best

func _evaluate(pos) -> float:
    var score=0.0
    for p in pos.board:
        if p!=0: score+=side_of(p)*VALUES[absi(p)]
    return score if pos.white_to_move else -score

func side_of(v): return 1 if v>0 else (-1 if v<0 else 0)


func _shatter_piece(victim:Node3D, origin:Vector3):
    # A captured piece breaks into many independently flying fragments.
    var source_color=Color("#e9dfc9") if victim.get("is_white") else Color("#202638")
    if victim.has_meta("piece_color"):
        source_color=victim.get_meta("piece_color")
    var shard_count=22
    for i in shard_count:
        var shard=MeshInstance3D.new()
        var mesh=BoxMesh.new()
        var sx=randf_range(0.045,0.12)
        mesh.size=Vector3(sx,randf_range(0.045,0.14),randf_range(0.045,0.12))
        shard.mesh=mesh
        shard.position=origin+Vector3(randf_range(-0.18,0.18),randf_range(0.05,0.9),randf_range(-0.18,0.18))
        var material=StandardMaterial3D.new()
        var tint=source_color.lerp(Color("#c69a50"),randf_range(0.0,0.28))
        material.albedo_color=tint
        material.metallic=0.5
        material.roughness=0.28
        material.transparency=BaseMaterial3D.TRANSPARENCY_ALPHA
        shard.material_override=material
        board_root.add_child(shard)
        var direction=Vector3(randf_range(-1.0,1.0),randf_range(0.25,1.45),randf_range(-1.0,1.0)).normalized()
        var distance=randf_range(0.65,1.65)
        var destination=shard.position+direction*distance+Vector3(0,randf_range(0.25,0.8),0)
        var duration=randf_range(0.48,0.88)
        var tween=create_tween()
        tween.set_parallel(true)
        tween.set_trans(Tween.TRANS_QUAD)
        tween.set_ease(Tween.EASE_OUT)
        tween.tween_property(shard,"position",destination,duration)
        tween.tween_property(shard,"rotation",Vector3(randf_range(-8,8),randf_range(-8,8),randf_range(-8,8)),duration)
        tween.tween_property(shard,"scale",Vector3.ZERO,duration)
        tween.tween_property(material,"albedo_color",Color(tint.r,tint.g,tint.b,0.0),duration)
        tween.chain().tween_callback(shard.queue_free)
    victim.queue_free()

func _capture_fx(point:Vector3,kind:int):
    var flash=MeshInstance3D.new(); var s=SphereMesh.new(); s.radius=0.2; s.height=0.4; flash.mesh=s; flash.position=point; flash.material_override=_mat(Color("#ffb34f"),0.4); board_root.add_child(flash)
    var tween=create_tween(); tween.tween_property(flash,"scale",Vector3.ONE*4.0,0.3); tween.tween_callback(flash.queue_free)

func _sniper_fx(from_sq:int,to_sq:int):
    var a=Vector3(from_sq%8-3.5,0.8,from_sq/8-3.5); var b=Vector3(to_sq%8-3.5,0.8,to_sq/8-3.5)
    var beam=MeshInstance3D.new(); var mesh=CylinderMesh.new(); mesh.top_radius=0.025; mesh.bottom_radius=0.025; mesh.height=a.distance_to(b); beam.mesh=mesh; beam.position=(a+b)*0.5; beam.look_at(b,Vector3.UP); beam.rotate_object_local(Vector3.RIGHT,PI/2); beam.material_override=_mat(Color("#ffcf72"),0.6); board_root.add_child(beam)
    var tween=create_tween(); tween.tween_property(beam,"scale",Vector3(0.1,0.1,0.1),0.18); tween.tween_callback(beam.queue_free)
