extends RefCounted
class_name ChessRules

const EMPTY := 0
const PAWN := 1
const KNIGHT := 2
const BISHOP := 3
const ROOK := 4
const QUEEN := 5
const KING := 6

var board: Array[int] = []
var white_to_move := true
var castle := {"K": true, "Q": true, "k": true, "q": true}
var ep_square := -1
var halfmove := 0
var fullmove := 1

func _init():
    reset()

func reset():
    board.resize(64)
    board.fill(0)
    var back = [ROOK, KNIGHT, BISHOP, QUEEN, KING, BISHOP, KNIGHT, ROOK]
    for x in 8:
        board[x] = -back[x]
        board[8 + x] = -PAWN
        board[48 + x] = PAWN
        board[56 + x] = back[x]
    white_to_move = true
    castle = {"K": true, "Q": true, "k": true, "q": true}
    ep_square = -1
    halfmove = 0
    fullmove = 1

func inside(x:int, y:int) -> bool:
    return x >= 0 and x < 8 and y >= 0 and y < 8

func square(x:int, y:int) -> int:
    return y * 8 + x

func king_square(white:bool) -> int:
    var target = KING if white else -KING
    return board.find(target)

func attacked(sq:int, by_white:bool) -> bool:
    var x = sq % 8
    var y:int = sq / 8
    var pawn_y = y + (1 if by_white else -1)
    for dx in [-1, 1]:
        if inside(x + dx, pawn_y) and board[square(x + dx, pawn_y)] == (PAWN if by_white else -PAWN):
            return true
    for d in [[1,2],[2,1],[-1,2],[-2,1],[1,-2],[2,-1],[-1,-2],[-2,-1]]:
        var nx = x + d[0]; var ny = y + d[1]
        if inside(nx, ny) and board[square(nx,ny)] == (KNIGHT if by_white else -KNIGHT):
            return true
    for d in [[1,1],[1,-1],[-1,1],[-1,-1],[1,0],[-1,0],[0,1],[0,-1]]:
        var nx = x + d[0]; var ny = y + d[1]; var steps = 1
        while inside(nx,ny):
            var p = board[square(nx,ny)]
            if p != 0:
                if side_of(p) == (1 if by_white else -1):
                    var kind = absi(p)
                    if kind == QUEEN or (steps == 1 and kind == KING) or (kind == BISHOP and absi(d[0]) == absi(d[1])) or (kind == ROOK and (d[0] == 0 or d[1] == 0)):
                        return true
                break
            nx += d[0]; ny += d[1]; steps += 1
    return false

func in_check(white:bool) -> bool:
    var k = king_square(white)
    return k < 0 or attacked(k, not white)

func pseudo_moves(from_sq:int) -> Array[Dictionary]:
    var out:Array[Dictionary] = []
    var p = board[from_sq]
    if p == 0 or side_of(p) != (1 if white_to_move else -1):
        return out
    var x = from_sq % 8; var y:int = from_sq / 8; var side = side_of(p); var kind = absi(p)
    if kind == PAWN:
        var dir = -1 if side == 1 else 1
        var start_y = 6 if side == 1 else 1
        var last_y = 0 if side == 1 else 7
        if inside(x,y+dir) and board[square(x,y+dir)] == 0:
            add_move(out,from_sq,square(x,y+dir),QUEEN if y+dir == last_y else 0)
            if y == start_y and board[square(x,y+2*dir)] == 0:
                add_move(out,from_sq,square(x,y+2*dir))
        for dx in [-1,1]:
            if inside(x+dx,y+dir):
                var to = square(x+dx,y+dir)
                if board[to] != 0 and side_of(board[to]) == -side:
                    add_move(out,from_sq,to,QUEEN if y+dir == last_y else 0)
                elif to == ep_square:
                    out.append({"from":from_sq,"to":to,"promotion":0,"ep":true})
    elif kind == KNIGHT:
        for d in [[1,2],[2,1],[-1,2],[-2,1],[1,-2],[2,-1],[-1,-2],[-2,-1]]:
            var nx=x+d[0]; var ny=y+d[1]
            if inside(nx,ny) and (board[square(nx,ny)] == 0 or side_of(board[square(nx,ny)]) == -side):
                add_move(out,from_sq,square(nx,ny))
    elif kind == KING:
        for dx in range(-1,2):
            for dy in range(-1,2):
                if (dx != 0 or dy != 0) and inside(x+dx,y+dy):
                    var to=square(x+dx,y+dy)
                    if board[to] == 0 or side_of(board[to]) == -side: add_move(out,from_sq,to)
        var row = 7 if side == 1 else 0
        var key_k = "K" if side == 1 else "k"; var key_q = "Q" if side == 1 else "q"
        if from_sq == square(4,row) and not in_check(white_to_move):
            if castle[key_k] and board[square(5,row)] == 0 and board[square(6,row)] == 0 and board[square(7,row)] == side*ROOK and not attacked(square(5,row),side < 0) and not attacked(square(6,row),side < 0):
                add_move(out,from_sq,square(6,row))
            if castle[key_q] and board[square(1,row)] == 0 and board[square(2,row)] == 0 and board[square(3,row)] == 0 and board[square(0,row)] == side*ROOK and not attacked(square(3,row),side < 0) and not attacked(square(2,row),side < 0):
                add_move(out,from_sq,square(2,row))
    else:
        var dirs = []
        if kind == BISHOP or kind == QUEEN: dirs += [[1,1],[1,-1],[-1,1],[-1,-1]]
        if kind == ROOK or kind == QUEEN: dirs += [[1,0],[-1,0],[0,1],[0,-1]]
        for d in dirs:
            var nx=x+d[0]; var ny=y+d[1]
            while inside(nx,ny):
                var to=square(nx,ny)
                if board[to] == 0: add_move(out,from_sq,to)
                else:
                    if side_of(board[to]) == -side: add_move(out,from_sq,to)
                    break
                nx+=d[0]; ny+=d[1]
    return out

func add_move(out:Array[Dictionary], f:int, t:int, promo:int=0):
    out.append({"from":f,"to":t,"promotion":promo,"ep":false})

func legal_moves() -> Array[Dictionary]:
    var out:Array[Dictionary] = []
    for i in 64:
        if board[i] != 0 and side_of(board[i]) == (1 if white_to_move else -1):
            for m in pseudo_moves(i):
                var copy = clone()
                copy.make_move(m)
                if not copy.in_check(not copy.white_to_move):
                    out.append(m)
    return out

func legal_from(sq:int) -> Array[Dictionary]:
    var out:Array[Dictionary] = []
    for m in legal_moves():
        if m["from"] == sq: out.append(m)
    return out

func make_move(m:Dictionary):
    var f:int=m["from"]; var t:int=m["to"]; var p=board[f]; var side=side_of(p)
    if absi(p)==PAWN or board[t]!=0: halfmove=0
    else: halfmove+=1
    if m.get("ep",false): board[t+8*side]=0
    board[t]=p; board[f]=0
    if absi(p)==PAWN and (t/8==0 or t/8==7): board[t]=side*int(m.get("promotion",QUEEN))
    if absi(p)==KING:
        if side==1: castle["K"]=false; castle["Q"]=false
        else: castle["k"]=false; castle["q"]=false
        if absi(t-f)==2:
            var rook_from=56 if side==1 else 0
            var rook_to=56 if side==1 else 0
            if t>f: rook_from+=7; rook_to+=5
            else: rook_to+=3
            board[rook_to]=board[rook_from]; board[rook_from]=0
    if f==63 or t==63: castle["K"]=false
    if f==56 or t==56: castle["Q"]=false
    if f==7 or t==7: castle["k"]=false
    if f==0 or t==0: castle["q"]=false
    ep_square=int((f+t)/2) if absi(p)==PAWN and absi(t-f)==16 else -1
    if not white_to_move: fullmove+=1
    white_to_move=not white_to_move

func clone() -> ChessRules:
    var c=ChessRules.new()
    c.board=board.duplicate()
    c.white_to_move=white_to_move
    c.castle=castle.duplicate()
    c.ep_square=ep_square; c.halfmove=halfmove; c.fullmove=fullmove
    return c

func result_text() -> String:
    if legal_moves().is_empty():
        if in_check(white_to_move): return "МАТ — " + ("ЧЁРНЫЕ ПОБЕДИЛИ" if white_to_move else "БЕЛЫЕ ПОБЕДИЛИ")
        return "ПАТ — НИЧЬЯ"
    if halfmove>=100: return "НИЧЬЯ — ПРАВИЛО 50 ХОДОВ"
    if in_check(white_to_move): return "ШАХ — " + ("ХОД БЕЛЫХ" if white_to_move else "ХОД ЧЁРНЫХ")
    return "ХОД БЕЛЫХ" if white_to_move else "ХОД ЧЁРНЫХ"

func side_of(v:int) -> int: return 1 if v>0 else (-1 if v<0 else 0)
