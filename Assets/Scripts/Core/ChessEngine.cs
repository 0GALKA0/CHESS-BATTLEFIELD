using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
namespace ChessBattlefield.Core {
 public enum Side { White=1, Black=-1 }
 public enum PieceKind { None=0, Pawn=1, Knight=2, Bishop=3, Rook=4, Queen=5, King=6 }
 public readonly struct ChessMove : IEquatable<ChessMove> {
  public readonly int From,To; public readonly PieceKind Promotion;
  public ChessMove(int from,int to,PieceKind promotion=PieceKind.None){From=from;To=to;Promotion=promotion;}
  public static int Square(int f,int r)=>r*8+f; public static int File(int s)=>s&7; public static int Rank(int s)=>s>>3;
  public static int ParseSquare(string s)=>s.Length==2?Square(s[0]-'a',s[1]-'1'):-1;
  public override string ToString()=>$"{(char)('a'+File(From))}{Rank(From)+1}{(char)('a'+File(To))}{Rank(To)+1}{(Promotion==PieceKind.None?"":Promotion==PieceKind.Knight?"n":Promotion==PieceKind.Bishop?"b":Promotion==PieceKind.Rook?"r":"q")}";
  public bool Equals(ChessMove o)=>From==o.From&&To==o.To&&Promotion==o.Promotion; public override bool Equals(object o)=>o is ChessMove m&&Equals(m);
  public override int GetHashCode()=>(From*67)^(To*7)^(int)Promotion; public static bool operator==(ChessMove a,ChessMove b)=>a.Equals(b); public static bool operator!=(ChessMove a,ChessMove b)=>!a.Equals(b);
 }
 /// <summary>Orthodox chess rules: legal moves, check, mate, stalemate, castling, en-passant and promotion.</summary>
 public sealed class ChessPosition {
  readonly int[] board=new int[64]; public Side Turn{get;private set;}=Side.White; public int CastlingRights{get;private set;}=15;
  public int EnPassantSquare{get;private set;}=-1; public int HalfmoveClock{get;private set;} public int FullmoveNumber{get;private set;}=1;
  public int this[int s]=>board[s]; public int this[int f,int r]=>board[ChessMove.Square(f,r)];
  public ChessPosition(){SetInitial();} ChessPosition(ChessPosition p){Array.Copy(p.board,board,64);Turn=p.Turn;CastlingRights=p.CastlingRights;EnPassantSquare=p.EnPassantSquare;HalfmoveClock=p.HalfmoveClock;FullmoveNumber=p.FullmoveNumber;}
  public ChessPosition Clone()=>new ChessPosition(this); public void SetInitial()=>LoadFen("rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1");
  public void LoadFen(string fen){var p=fen.Split(' ');if(p.Length<4)throw new ArgumentException("Invalid FEN");Array.Clear(board,0,64);var rows=p[0].Split('/');if(rows.Length!=8)throw new ArgumentException("Invalid FEN");
   for(int row=0;row<8;row++){int f=0,r=7-row;foreach(char c in rows[row]){if(char.IsDigit(c))f+=c-'0';else{int k=CharToPiece(char.ToLowerInvariant(c));if(f>7)throw new ArgumentException("Invalid FEN row");board[ChessMove.Square(f++,r)]=char.IsUpper(c)?k:-k;}}if(f!=8)throw new ArgumentException("Invalid FEN row");}
   Turn=p[1]=="w"?Side.White:Side.Black;CastlingRights=p[2]=="-"?0:(p[2].Contains("K")?1:0)|(p[2].Contains("Q")?2:0)|(p[2].Contains("k")?4:0)|(p[2].Contains("q")?8:0);
   EnPassantSquare=p[3]=="-"?-1:ChessMove.ParseSquare(p[3]);HalfmoveClock=p.Length>4?int.Parse(p[4],CultureInfo.InvariantCulture):0;FullmoveNumber=p.Length>5?int.Parse(p[5],CultureInfo.InvariantCulture):1;
  }
  static int CharToPiece(char c){switch(c){case 'p':return 1;case 'n':return 2;case 'b':return 3;case 'r':return 4;case 'q':return 5;case 'k':return 6;default:throw new ArgumentException("Invalid FEN piece");}}
  static char PieceToChar(int p){char c=p==0?' ':p==1?'p':p==2?'n':p==3?'b':p==4?'r':p==5?'q':'k';return p>0?char.ToUpperInvariant(c):c;}
  public string ToFen(){var b=new StringBuilder();for(int r=7;r>=0;r--){int e=0;for(int f=0;f<8;f++){int v=this[f,r];if(v==0)e++;else{if(e>0){b.Append(e);e=0;}b.Append(PieceToChar(v));}}if(e>0)b.Append(e);if(r>0)b.Append('/');}
   b.Append(Turn==Side.White?" w ":" b ");b.Append(CastlingRights==0?"-":((CastlingRights&1)!=0?"K":"")+((CastlingRights&2)!=0?"Q":"")+((CastlingRights&4)!=0?"k":"")+((CastlingRights&8)!=0?"q":""));b.Append(' ').Append(EnPassantSquare<0?"-":$"{(char)('a'+ChessMove.File(EnPassantSquare))}{ChessMove.Rank(EnPassantSquare)+1}").Append(' ').Append(HalfmoveClock).Append(' ').Append(FullmoveNumber);return b.ToString();}
  public int FindKing(Side s){int t=6*(int)s;for(int i=0;i<64;i++)if(board[i]==t)return i;return -1;} public bool IsInCheck(Side s){int k=FindKing(s);return k<0||IsSquareAttacked(k,Opposite(s));}
  public static Side Opposite(Side s)=>s==Side.White?Side.Black:Side.White; static bool Inside(int f,int r)=>f>=0&&f<8&&r>=0&&r<8;
  public bool IsSquareAttacked(int sq,Side by){int f=ChessMove.File(sq),r=ChessMove.Rank(sq),sign=(int)by,pr=r-sign;
   for(int df=-1;df<=1;df+=2)if(Inside(f+df,pr)&&board[ChessMove.Square(f+df,pr)]==sign)return true;
   int[,] nd={{1,2},{2,1},{2,-1},{1,-2},{-1,-2},{-2,-1},{-2,1},{-1,2}};for(int i=0;i<8;i++)if(Inside(f+nd[i,0],r+nd[i,1])&&board[ChessMove.Square(f+nd[i,0],r+nd[i,1])]==sign*2)return true;
   for(int df=-1;df<=1;df++)for(int dr=-1;dr<=1;dr++){if(df==0&&dr==0)continue;int nf=f+df,nr=r+dr,d=1;while(Inside(nf,nr)){int v=board[ChessMove.Square(nf,nr)];if(v!=0){int k=Math.Abs(v);if(Math.Sign(v)==sign&&(k==6&&d==1||k==5||k==4&&(df==0||dr==0)||k==3&&df!=0&&dr!=0))return true;break;}nf+=df;nr+=dr;d++;}}return false;
  }
  public List<ChessMove> GetLegalMoves(){var pseudo=GeneratePseudoMoves();var legal=new List<ChessMove>(pseudo.Count);foreach(var m in pseudo){var c=Clone();c.ApplyUnchecked(m);if(!c.IsInCheck(Turn))legal.Add(m);}return legal;}
  public List<ChessMove> GetLegalMovesFrom(int s){var a=GetLegalMoves();var b=new List<ChessMove>();foreach(var m in a)if(m.From==s)b.Add(m);return b;}
  List<ChessMove> GeneratePseudoMoves(){var m=new List<ChessMove>(48);for(int s=0;s<64;s++){int p=board[s];if(p==0||Math.Sign(p)!=(int)Turn)continue;int f=ChessMove.File(s),r=ChessMove.Rank(s),k=Math.Abs(p),dir=(int)Turn;
   if(k==1){int nr=r+dir;if(Inside(f,nr)&&board[ChessMove.Square(f,nr)]==0){AddPawn(m,s,ChessMove.Square(f,nr),nr);if((Turn==Side.White?r==1:r==6)&&board[ChessMove.Square(f,r+2*dir)]==0)m.Add(new ChessMove(s,ChessMove.Square(f,r+2*dir)));}for(int df=-1;df<=1;df+=2){int nf=f+df;if(!Inside(nf,nr))continue;int to=ChessMove.Square(nf,nr),v=board[to];if(v!=0&&Math.Sign(v)!=dir&&Math.Abs(v)!=6)AddPawn(m,s,to,nr);else if(to==EnPassantSquare)m.Add(new ChessMove(s,to));}}
   else if(k==2){int[,] d={{1,2},{2,1},{2,-1},{1,-2},{-1,-2},{-2,-1},{-2,1},{-1,2}};for(int i=0;i<8;i++)AddTarget(m,s,f+d[i,0],r+d[i,1]);}
   else if(k==6){for(int df=-1;df<=1;df++)for(int dr=-1;dr<=1;dr++)if(df!=0||dr!=0)Slide(m,s,f,r,df,dr,true);AddCastles(m,s);}
   else{bool diag=k==3||k==5,straight=k==4||k==5;if(diag)for(int df=-1;df<=1;df+=2)for(int dr=-1;dr<=1;dr+=2)Slide(m,s,f,r,df,dr,false);if(straight)for(int df=-1;df<=1;df++)for(int dr=-1;dr<=1;dr++)if((df==0)^(dr==0))Slide(m,s,f,r,df,dr,false);}
  }return m;}
  static void AddPawn(List<ChessMove> m,int f,int t,int rank){if(rank==0||rank==7){m.Add(new ChessMove(f,t,PieceKind.Queen));m.Add(new ChessMove(f,t,PieceKind.Rook));m.Add(new ChessMove(f,t,PieceKind.Bishop));m.Add(new ChessMove(f,t,PieceKind.Knight));}else m.Add(new ChessMove(f,t));}
  void AddTarget(List<ChessMove> m,int from,int f,int r){if(!Inside(f,r))return;int v=board[ChessMove.Square(f,r)];if(v==0||Math.Sign(v)!=(int)Turn&&Math.Abs(v)!=6)m.Add(new ChessMove(from,ChessMove.Square(f,r)));}
  void Slide(List<ChessMove> m,int from,int f,int r,int df,int dr,bool one){int nf=f+df,nr=r+dr;while(Inside(nf,nr)){int to=ChessMove.Square(nf,nr),v=board[to];if(v==0)m.Add(new ChessMove(from,to));else{if(Math.Sign(v)!=(int)Turn&&Math.Abs(v)!=6)m.Add(new ChessMove(from,to));break;}if(one)break;nf+=df;nr+=dr;}}
  void AddCastles(List<ChessMove> m,int s){if(Turn==Side.White&&s==4&&!IsSquareAttacked(4,Side.Black)){if((CastlingRights&1)!=0&&board[5]==0&&board[6]==0&&board[7]==4&&!IsSquareAttacked(5,Side.Black)&&!IsSquareAttacked(6,Side.Black))m.Add(new ChessMove(4,6));if((CastlingRights&2)!=0&&board[1]==0&&board[2]==0&&board[3]==0&&board[0]==4&&!IsSquareAttacked(3,Side.Black)&&!IsSquareAttacked(2,Side.Black))m.Add(new ChessMove(4,2));}
   if(Turn==Side.Black&&s==60&&!IsSquareAttacked(60,Side.White)){if((CastlingRights&4)!=0&&board[61]==0&&board[62]==0&&board[63]==-4&&!IsSquareAttacked(61,Side.White)&&!IsSquareAttacked(62,Side.White))m.Add(new ChessMove(60,62));if((CastlingRights&8)!=0&&board[57]==0&&board[58]==0&&board[59]==0&&board[56]==-4&&!IsSquareAttacked(59,Side.White)&&!IsSquareAttacked(58,Side.White))m.Add(new ChessMove(60,58));}}
  public bool TryMakeMove(ChessMove move){if(!GetLegalMoves().Contains(move))return false;ApplyUnchecked(move);return true;}
  public void ApplyUnchecked(ChessMove m){int from=m.From,to=m.To,p=board[from],k=Math.Abs(p),captured=board[to],dir=(int)Turn;if(k==1&&to==EnPassantSquare&&captured==0)board[to-8*dir]=0;
   if(k==6&&Math.Abs(to-from)==2){if(to>from){board[from+1]=board[from+3];board[from+3]=0;}else{board[from-1]=board[from-4];board[from-4]=0;}}
   board[from]=0;board[to]=m.Promotion==PieceKind.None?p:(int)m.Promotion*dir;if(k==6)CastlingRights&=Turn==Side.White?12:3;
   if(from==0||to==0)CastlingRights&=~2;if(from==7||to==7)CastlingRights&=~1;if(from==56||to==56)CastlingRights&=~8;if(from==63||to==63)CastlingRights&=~4;
   EnPassantSquare=k==1&&Math.Abs(to-from)==16?(from+to)/2:-1;HalfmoveClock=k==1||captured!=0?0:HalfmoveClock+1;if(Turn==Side.Black)FullmoveNumber++;Turn=Opposite(Turn);}
  public bool IsCheckmate()=>IsInCheck(Turn)&&GetLegalMoves().Count==0;public bool IsStalemate()=>!IsInCheck(Turn)&&GetLegalMoves().Count==0;public bool IsDrawByFiftyMoveRule()=>HalfmoveClock>=100;
  public bool IsInsufficientMaterial(){int minors=0,bishops=0,color=-1;for(int i=0;i<64;i++){int p=Math.Abs(board[i]);if(p==1||p==4||p==5)return false;if(p==2)minors++;if(p==3){minors++;bishops++;int c=(ChessMove.File(i)+ChessMove.Rank(i))&1;if(color<0)color=c;else if(color!=c)return false;}}return minors<=1||bishops==minors;}
 }
}