using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace ChessBattlefield.Core
{
    public enum Side { White = 1, Black = -1 }
    public enum PieceKind { None = 0, Pawn = 1, Knight = 2, Bishop = 3, Rook = 4, Queen = 5, King = 6 }

    public readonly struct ChessMove : IEquatable<ChessMove>
    {
        public readonly int From, To;
        public readonly PieceKind Promotion;
        public ChessMove(int from, int to, PieceKind promotion = PieceKind.None) { From = from; To = to; Promotion = promotion; }
        public static int Square(int file, int rank) => rank * 8 + file;
        public static int File(int square) => square & 7;
        public static int Rank(int square) => square >> 3;
        public static int ParseSquare(string s) => s.Length == 2 ? Square(s[0] - 'a', s[1] - '1') : -1;
        public override string ToString() => $"{(char)('a' + File(From))}{Rank(From) + 1}{(char)('a' + File(To))}{Rank(To) + 1}{(Promotion == PieceKind.None ? "" : Promotion == PieceKind.Knight ? "n" : Promotion == PieceKind.Bishop ? "b" : Promotion == PieceKind.Rook ? "r" : "q")}";
        public bool Equals(ChessMove other) => From == other.From && To == other.To && Promotion == other.Promotion;
        public override bool Equals(object obj) => obj is ChessMove other && Equals(other);
        public override int GetHashCode() => (From * 67) ^ (To * 7) ^ (int)Promotion;
        public static bool operator ==(ChessMove a, ChessMove b) => a.Equals(b);
        public static bool operator !=(ChessMove a, ChessMove b) => !a.Equals(b);
    }

    /// <summary>Complete orthodox chess rules: legal moves, check, mate, stalemate, castling, en-passant and promotion.</summary>
    public sealed class ChessPosition
    {
        // White pieces are positive, black pieces negative. Index 0 is a1, index 63 is h8.
        private readonly int[] board = new int[64];
        public Side Turn { get; private set; } = Side.White;
        public int CastlingRights { get; private set; } = 15; // KQkq
        public int EnPassantSquare { get; private set; } = -1;
        public int HalfmoveClock { get; private set; }
        public int FullmoveNumber { get; private set; } = 1;
        public int this[int square] => board[square];
        public int this[int file, int rank] => board[ChessMove.Square(file, rank)];
        public ChessPosition() { SetInitial(); }
        private ChessPosition(ChessPosition other)
        {
            Array.Copy(other.board, board, 64); Turn = other.Turn; CastlingRights = other.CastlingRights;
            EnPassantSquare = other.EnPassantSquare; HalfmoveClock = other.HalfmoveClock; FullmoveNumber = other.FullmoveNumber;
        }
        public ChessPosition Clone() => new ChessPosition(this);
        public void SetInitial() => LoadFen("rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1");
        public void LoadFen(string fen)
        {
            var p = fen.Split(' '); if (p.Length < 4) throw new ArgumentException("Invalid FEN");
            Array.Clear(board, 0, board.Length); var rows = p[0].Split('/'); if (rows.Length != 8) throw new ArgumentException("Invalid FEN board");
            for (int row = 0; row < 8; row++) { int file = 0, rank = 7 - row; foreach (char c in rows[row]) { if (char.IsDigit(c)) file += c - '0'; else { int kind = CharToPiece(char.ToLowerInvariant(c)); board[ChessMove.Square(file++, rank)] = char.IsUpper(c) ? kind : -kind; } } if (file != 8) throw new ArgumentException("Invalid FEN row"); }
            Turn = p[1] == "w" ? Side.White : Side.Black; CastlingRights = p[2] == "-" ? 0 : (p[2].Contains("K") ? 1 : 0) | (p[2].Contains("Q") ? 2 : 0) | (p[2].Contains("k") ? 4 : 0) | (p[2].Contains("q") ? 8 : 0);
            EnPassantSquare = p[3] == "-" ? -1 : ChessMove.ParseSquare(p[3]); HalfmoveClock = p.Length > 4 ? int.Parse(p[4], CultureInfo.InvariantCulture) : 0; FullmoveNumber = p.Length > 5 ? int.Parse(p[5], CultureInfo.InvariantCulture) : 1;
        }
        private static int CharToPiece(char c) { switch (c) { case 'p': return 1; case 'n': return 2; case 'b': return 3; case 'r': return 4; case 'q': return 5; case 'k': return 6; default: throw new ArgumentException("Invalid FEN piece"); } }
        private static char PieceToChar(int p) { int k = Math.Abs(p); char c = k == 0 ? ' ' : k == 1 ? 'p' : k == 2 ? 'n' : k == 3 ? 'b' : k == 4 ? 'r' : k == 5 ? 'q' : 'k'; return p > 0 ? char.ToUpperInvariant(c) : c; }
        public string RepetitionKey() { var fields = ToFen().Split(' '); bool legalEnPassant = false; if (EnPassantSquare >= 0) { foreach (var move in GetLegalMoves()) { if (move.To == EnPassantSquare && Math.Abs(board[move.From]) == 1) { legalEnPassant = true; break; } } } return fields[0] + " " + fields[1] + " " + fields[2] + " " + (legalEnPassant ? fields[3] : "-"); }
        public string ToFen()
        {
            var b = new StringBuilder(); for (int r = 7; r >= 0; r--) { int empty = 0; for (int f = 0; f < 8; f++) { int v = this[f, r]; if (v == 0) empty++; else { if (empty > 0) { b.Append(empty); empty = 0; } b.Append(PieceToChar(v)); } } if (empty > 0) b.Append(empty); if (r > 0) b.Append('/'); }
            b.Append(Turn == Side.White ? " w " : " b "); b.Append(CastlingRights == 0 ? "-" : ((CastlingRights & 1) != 0 ? "K" : "") + ((CastlingRights & 2) != 0 ? "Q" : "") + ((CastlingRights & 4) != 0 ? "k" : "") + ((CastlingRights & 8) != 0 ? "q" : "")); b.Append(' '); b.Append(EnPassantSquare < 0 ? "-" : $"{(char)('a' + ChessMove.File(EnPassantSquare))}{ChessMove.Rank(EnPassantSquare) + 1}"); b.Append(' ').Append(HalfmoveClock).Append(' ').Append(FullmoveNumber); return b.ToString();
        }
        public int FindKing(Side side) { int target = 6 * (int)side; for (int i = 0; i < 64; i++) if (board[i] == target) return i; return -1; }
        public bool IsInCheck(Side side) { int k = FindKing(side); return k < 0 || IsSquareAttacked(k, Opposite(side)); }
        public static Side Opposite(Side side) => side == Side.White ? Side.Black : Side.White;
        public bool IsSquareAttacked(int sq, Side by)
        {
            int f = ChessMove.File(sq), r = ChessMove.Rank(sq), sign = (int)by;
            int pawnSourceRank = r - sign;
            for (int df = -1; df <= 1; df += 2) if (Inside(f + df, pawnSourceRank) && board[ChessMove.Square(f + df, pawnSourceRank)] == sign) return true;
            int[,] knight = { {1,2},{2,1},{2,-1},{1,-2},{-1,-2},{-2,-1},{-2,1},{-1,2} };
            for (int i = 0; i < 8; i++) if (Inside(f + knight[i,0], r + knight[i,1]) && board[ChessMove.Square(f + knight[i,0], r + knight[i,1])] == sign * 2) return true;
            for (int df = -1; df <= 1; df++) for (int dr = -1; dr <= 1; dr++) { if (df == 0 && dr == 0) continue; int nf=f+df,nr=r+dr,dist=1; while (Inside(nf,nr)) { int v=board[ChessMove.Square(nf,nr)]; if(v!=0){ if(Math.Sign(v)==sign && (Math.Abs(v)==6 && dist==1 || Math.Abs(v)==5 || Math.Abs(v)==4 && (df==0||dr==0) || Math.Abs(v)==3 && (df!=0&&dr!=0))) return true; break; } nf+=df; nr+=dr; dist++; } }
            return false;
        }
        private static bool Inside(int f, int r) => f >= 0 && f < 8 && r >= 0 && r < 8;
        public List<ChessMove> GetLegalMoves()
        {
            var pseudo = GeneratePseudoMoves(); var legal = new List<ChessMove>(pseudo.Count);
            foreach (var m in pseudo) { var copy = Clone(); copy.ApplyUnchecked(m); if (!copy.IsInCheck(Turn)) legal.Add(m); }
            return legal;
        }
        public List<ChessMove> GetLegalMovesFrom(int square) { var all=GetLegalMoves(); var result=new List<ChessMove>(); foreach(var m in all) if(m.From==square) result.Add(m); return result; }
        private List<ChessMove> GeneratePseudoMoves()
        {
            var moves = new List<ChessMove>(48); for (int sq=0;sq<64;sq++) { int piece=board[sq]; if(piece==0||Math.Sign(piece)!=(int)Turn) continue; int f=ChessMove.File(sq),r=ChessMove.Rank(sq),kind=Math.Abs(piece),dir=(int)Turn;
                if(kind==1){ int nr=r+dir; if(Inside(f,nr)&&board[ChessMove.Square(f,nr)]==0){ AddPawnMove(moves,sq,ChessMove.Square(f,nr),nr); if((Turn==Side.White?r==1:r==6)&&board[ChessMove.Square(f,r+2*dir)]==0)moves.Add(new ChessMove(sq,ChessMove.Square(f,r+2*dir))); } for(int df=-1;df<=1;df+=2){int nf=f+df;if(!Inside(nf,nr))continue;int to=ChessMove.Square(nf,nr),target=board[to];if(target!=0&&Math.Sign(target)!=dir&&Math.Abs(target)!=6)AddPawnMove(moves,sq,to,nr);else if(to==EnPassantSquare)moves.Add(new ChessMove(sq,to));} }
                else if(kind==2){int[,] d={{1,2},{2,1},{2,-1},{1,-2},{-1,-2},{-2,-1},{-2,1},{-1,2}};for(int i=0;i<8;i++)AddTarget(moves,sq,f+d[i,0],r+d[i,1]);}
                else { if(kind==6){for(int df=-1;df<=1;df++)for(int dr=-1;dr<=1;dr++)if(df!=0||dr!=0)Slide(moves,sq,f,r,df,dr,true);AddCastles(moves,sq);}else{bool diagonal=kind==3||kind==5,straight=kind==4||kind==5;if(diagonal)for(int df=-1;df<=1;df+=2)for(int dr=-1;dr<=1;dr+=2)Slide(moves,sq,f,r,df,dr,false);if(straight)for(int df=-1;df<=1;df++)for(int dr=-1;dr<=1;dr++)if((df==0)^(dr==0))Slide(moves,sq,f,r,df,dr,false);} }
            } return moves;
        }
        private void AddPawnMove(List<ChessMove> moves,int from,int to,int rank){if(rank==0||rank==7){moves.Add(new ChessMove(from,to,PieceKind.Queen));moves.Add(new ChessMove(from,to,PieceKind.Rook));moves.Add(new ChessMove(from,to,PieceKind.Bishop));moves.Add(new ChessMove(from,to,PieceKind.Knight));}else moves.Add(new ChessMove(from,to));}
        private void AddTarget(List<ChessMove> m,int from,int f,int r){if(!Inside(f,r))return;int v=board[ChessMove.Square(f,r)];if(v==0||Math.Sign(v)!=(int)Turn&&Math.Abs(v)!=6)m.Add(new ChessMove(from,ChessMove.Square(f,r)));}
        private void Slide(List<ChessMove> m,int from,int f,int r,int df,int dr,bool one){int nf=f+df,nr=r+dr;while(Inside(nf,nr)){int to=ChessMove.Square(nf,nr),v=board[to];if(v==0)m.Add(new ChessMove(from,to));else{if(Math.Sign(v)!=(int)Turn&&Math.Abs(v)!=6)m.Add(new ChessMove(from,to));break;}if(one)break;nf+=df;nr+=dr;}}
        private void AddCastles(List<ChessMove> m,int kingSq)
        {
            if(Turn==Side.White&&kingSq==4&&!IsSquareAttacked(4,Side.Black)){if((CastlingRights&1)!=0&&board[5]==0&&board[6]==0&&board[7]==4&&!IsSquareAttacked(5,Side.Black)&&!IsSquareAttacked(6,Side.Black))m.Add(new ChessMove(4,6));if((CastlingRights&2)!=0&&board[1]==0&&board[2]==0&&board[3]==0&&board[0]==4&&!IsSquareAttacked(3,Side.Black)&&!IsSquareAttacked(2,Side.Black))m.Add(new ChessMove(4,2));}
            if(Turn==Side.Black&&kingSq==60&&!IsSquareAttacked(60,Side.White)){if((CastlingRights&4)!=0&&board[61]==0&&board[62]==0&&board[63]==-4&&!IsSquareAttacked(61,Side.White)&&!IsSquareAttacked(62,Side.White))m.Add(new ChessMove(60,62));if((CastlingRights&8)!=0&&board[57]==0&&board[58]==0&&board[59]==0&&board[56]==-4&&!IsSquareAttacked(59,Side.White)&&!IsSquareAttacked(58,Side.White))m.Add(new ChessMove(60,58));}
        }
        public bool TryMakeMove(ChessMove move){var legal=GetLegalMoves();if(!legal.Contains(move))return false;ApplyUnchecked(move);return true;}
        public void ApplyUnchecked(ChessMove move)
        {
            int from=move.From,to=move.To,piece=board[from],kind=Math.Abs(piece),captured=board[to],dir=(int)Turn; if(kind==1&&to==EnPassantSquare&&captured==0)board[to-8*dir]=0;
            if(kind==6&&Math.Abs(to-from)==2){if(to>from){board[from+1]=board[from+3];board[from+3]=0;}else{board[from-1]=board[from-4];board[from-4]=0;}}
            board[from]=0;board[to]=move.Promotion==PieceKind.None?piece:(int)move.Promotion*dir;
            if(kind==6)CastlingRights&=Turn==Side.White?12:3; if(from==0||to==0)CastlingRights&=~2;if(from==7||to==7)CastlingRights&=~1;if(from==56||to==56)CastlingRights&=~8;if(from==63||to==63)CastlingRights&=~4;
            EnPassantSquare=kind==1&&Math.Abs(to-from)==16?(from+to)/2:-1; HalfmoveClock=kind==1||captured!=0?0:HalfmoveClock+1;if(Turn==Side.Black)FullmoveNumber++;Turn=Opposite(Turn);
        }
        public bool IsCheckmate(){return IsInCheck(Turn)&&GetLegalMoves().Count==0;}
        public bool IsStalemate(){return !IsInCheck(Turn)&&GetLegalMoves().Count==0;}
        public bool IsDrawByFiftyMoveRule()=>HalfmoveClock>=100;
        public bool IsDrawBySeventyFiveMoveRule()=>HalfmoveClock>=150;
        public bool IsInsufficientMaterial()
        {
            int minors=0,bishops=0,bishopColor=-1;for(int i=0;i<64;i++){int p=Math.Abs(board[i]);if(p==1||p==4||p==5)return false;if(p==2)minors++;if(p==3){minors++;bishops++;int c=(ChessMove.File(i)+ChessMove.Rank(i))&1;if(bishopColor<0)bishopColor=c;else if(bishopColor!=c)return false;}}return minors<=1||bishops==minors;
        }
    }
}