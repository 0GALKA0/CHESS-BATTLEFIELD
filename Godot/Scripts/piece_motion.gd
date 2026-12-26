extends Node3D
class_name ChessPieceMotion

@export var piece_kind := 1
@export var is_white := true
var phase := 0.0
var rest_position := Vector3.ZERO
var rest_rotation := Vector3.ZERO
var animating := false

func _ready():
    rest_position=position
    rest_rotation=rotation

func _process(delta:float):
    if animating: return
    phase += delta
    var wave=sin(phase*1.35)
    position=rest_position
    rotation=rest_rotation
    match piece_kind:
        1: # Pawn — cautious breathing
            position.y += absf(wave)*0.018
        2: # Knight — alert head/horse-like sway
            rotation.z += wave*0.035
            rotation.y += sin(phase*0.7)*0.045
        3: # Bishop sniper — controlled scope scan
            rotation.y += sin(phase*0.42)*0.055
            position.y += sin(phase*1.1)*0.012
        4: # Rook — heavy mechanical vibration
            rotation.y += sin(phase*0.8)*0.012
        5: # Queen — confident flowing motion
            rotation.y += wave*0.075
            position.y += absf(wave)*0.025
        6: # King — slow commanding movement
            rotation.y += sin(phase*0.45)*0.025
            position.y += absf(wave*0.5)*0.012

func play_attack(target_position:Vector3, duration:float=0.42) -> Tween:
    animating=true
    var tween=create_tween()
    tween.set_trans(Tween.TRANS_CUBIC)
    tween.set_ease(Tween.EASE_OUT)
    match piece_kind:
        1: # quick pawn strike
            tween.tween_property(self,"position",target_position+Vector3(0,0.12,0),duration*0.45)
            tween.tween_property(self,"position",rest_position,duration*0.55)
        2: # knight leap and landing
            tween.tween_property(self,"position",target_position+Vector3(0,0.95,0),duration*0.55)
            tween.parallel().tween_property(self,"rotation:z",rest_rotation.z+0.38,duration*0.55)
            tween.tween_property(self,"position",target_position,duration*0.2)
            tween.tween_property(self,"position",rest_position,duration*0.25)
            tween.parallel().tween_property(self,"rotation",rest_rotation,duration*0.25)
        3: # sniper braces, recoils, settles
            tween.tween_property(self,"rotation:y",rest_rotation.y-0.09,duration*0.25)
            tween.tween_interval(0.10)
            tween.tween_property(self,"position",rest_position+Vector3(0,0,-0.10),duration*0.12)
            tween.tween_property(self,"position",rest_position,duration*0.5)
            tween.parallel().tween_property(self,"rotation",rest_rotation,duration*0.5)
        4: # rook heavy overhead slam
            tween.tween_property(self,"position",rest_position+Vector3(0,0.35,0),duration*0.35)
            tween.tween_property(self,"position",rest_position+Vector3(0,-0.06,0),duration*0.18)
            tween.tween_property(self,"position",rest_position,duration*0.47)
        5: # queen sweeping combo
            tween.tween_property(self,"rotation:y",rest_rotation.y+0.75,duration*0.4)
            tween.parallel().tween_property(self,"position",target_position+Vector3(0,0.35,0),duration*0.4)
            tween.tween_property(self,"rotation",rest_rotation,duration*0.6)
            tween.parallel().tween_property(self,"position",rest_position,duration*0.6)
        6: # king decisive lunge
            tween.tween_property(self,"position",target_position+Vector3(0,0.2,0),duration*0.55)
            tween.parallel().tween_property(self,"rotation:x",rest_rotation.x-0.12,duration*0.55)
            tween.tween_property(self,"position",rest_position,duration*0.45)
            tween.parallel().tween_property(self,"rotation",rest_rotation,duration*0.45)
    tween.finished.connect(_finish_attack)
    return tween

func _finish_attack():
    position=rest_position
    rotation=rest_rotation
    animating=false
