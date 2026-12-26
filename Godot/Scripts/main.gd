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
    var root=Node3D.new()
    root.set_script(PieceMotion)
    root.set("piece_kind",kind)
    root.set("is_white",white)
    var color=Color("#e9dfc9") if white else Color("#202638")
    var gold=_mat(Color("#c69a50"),0.82,0.22)
    var body=_mat(color,0.48,0.3)
    _add_cylinder(root,0.28,0.35,0.16,body,0.12)
    _add_cylinder(root,0.21,0.24,0.45,body,0.38)
    match kind:
        1:
            _add_sphere(root,0.19,0.65,body)
        2:
            # Knight: sculpted horse head, muzzle, ears and swept mane
            _add_box(root,Vector3(0.20,0.46,0.18),Vector3(-0.02,0.76,0),body)
            var horse_head=MeshInstance3D.new(); var hs=SphereMesh.new(); hs.radius=0.19; hs.height=0.38
            horse_head.mesh=hs; horse_head.position=Vector3(0.12,0.94,-0.01); horse_head.material_override=body; root.add_child(horse_head)
            _add_box(root,Vector3(0.23,0.12,0.14),Vector3(0.25,0.85,-0.02),body)
            _add_box(root,Vector3(0.08,0.22,0.07),Vector3(0.02,1.12,-0.09),gold)
            _add_box(root,Vector3(0.08,0.22,0.07),Vector3(0.02,1.12,0.09),gold)
            for i in 3:
                _add_box(root,Vector3(0.10,0.20,0.12),Vector3(-0.15,0.96-i*0.10,0),gold)
            var eye=MeshInstance3D.new(); var es=SphereMesh.new(); es.radius=0.025; es.height=0.05
            eye.mesh=es; eye.position=Vector3(0.23,0.99,-0.15); eye.material_override=gold; root.add_child(eye)
        3:
            _add_cylinder(root,0.17,0.12,0.24,gold,0.66)
            _add_sphere(root,0.15,0.85,body)
            # Bishop sniper rifle and scope silhouette
            var rifle=MeshInstance3D.new(); var b=BoxMesh.new(); b.size=Vector3(0.62,0.10,0.12); rifle.mesh=b; rifle.position=Vector3(0.28,0.78,0); rifle.material_override=gold; root.add_child(rifle)
            var scope=MeshInstance3D.new(); var c=CylinderMesh.new(); c.top_radius=0.055; c.bottom_radius=0.055; c.height=0.23; scope.mesh=c; scope.rotation_degrees.z=90; scope.position=Vector3(0.25,0.9,0); scope.material_override=body; root.add_child(scope)
        4:
            # Rook: fortified tower with battlements and arrow slits
            _add_cylinder(root,0.28,0.28,0.35,body,0.7)
            _add_cylinder(root,0.30,0.22,0.10,gold,0.92)
            for x in [-0.18,0.0,0.18]:
                for z in [-0.18,0.18]: _add_box(root,Vector3(0.09,0.20,0.09),Vector3(x,1.05,z),gold)
            for z in [-0.18,0.18]:
                for x in [-0.16,0.16]: _add_box(root,Vector3(0.045,0.14,0.035),Vector3(x,0.72,z),gold)
        5:
            # Queen: raised crown with four jewel points
            _add_cylinder(root,0.18,0.32,0.3,gold,0.78)
            _add_sphere(root,0.12,0.9,body)
            for x in [-0.13,0.13]:
                for z in [-0.10,0.10]: _add_sphere(root,0.045,1.08,gold)
        6:
            _add_cylinder(root,0.2,0.2,0.35,gold,0.8)
            _add_sphere(root,0.18,0.94,body)
            # King: unmistakable royal cross finial
            _add_box(root,Vector3(0.09,0.36,0.09),Vector3(0,1.22,0),gold)
            _add_box(root,Vector3(0.3,0.075,0.09),Vector3(0,1.27,0),gold)
            _add_sphere(root,0.07,1.43,gold)
    return root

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
    if ai_enabled and not game.white_to_move and not game.result_text().begins_with("МАТ") and not game.result_text().begins_with("ПАТ"):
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
