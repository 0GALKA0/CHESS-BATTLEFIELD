extends SceneTree

const Rules = preload("res://Scripts/chess_rules.gd")

func _initialize():
    var game=Rules.new()
    assert(game.legal_moves().size()==20, "Starting position must have 20 legal moves")
    var e2=52
    var e2_moves=game.legal_from(e2)
    assert(e2_moves.size()==2, "e2 pawn must have two opening moves")
    var e4_move={}
    for m in e2_moves:
        if m.to==36: e4_move=m
    assert(not e4_move.is_empty(), "e2-e4 must be legal")
    game.make_move(e4_move)
    assert(not game.white_to_move, "Black must move after e4")
    assert(game.board[36]==Rules.PAWN, "White pawn must be on e4")
    assert(game.legal_moves().size()==20, "Black must have 20 replies after e4")
    print("Godot chess smoke tests passed")
    quit(0)
