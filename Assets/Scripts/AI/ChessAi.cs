using System.Collections.Generic;
using ChessBattlefield.Core;
namespace ChessBattlefield.AI {
 public sealed class ChessAi {
  static readonly int[] Values={0,100,320,335,500,900,20000};int nodes;public int LastNodes{get;private set;}
  public ChessMove FindBestMove(ChessPosition p,int depth){var moves=p.GetLegalMoves();if(moves.Count==0)return default;nodes=0;Order(p,moves);ChessMove best=moves[0];int alpha=-32000,beta=32000;foreach(var m in moves){var c=p.Clone();c.ApplyUnchecked(m);int s=-Search(c,depth-1,-beta,-alpha,1);if(s>alpha){alpha=s;best=m;}}LastNodes=nodes;return best;}
  int Search(ChessPosition p,int d,int a,int b,int ply){nodes++;if(p.IsCheckmate())return -30000+ply;if(p.IsStalemate()||p.IsDrawByFiftyMoveRule()||p.IsInsufficientMaterial())return 0;if(d<=0)return Quiet(p,a,b,4);var ms=p.GetLegalMoves();Order(p,ms);int best=-32000;foreach(var m in ms){var c=p.Clone();c.ApplyUnchecked(m);int s=-Search(c,d-1,-b,-a,ply+1);if(s>best)best=s;if(s>a)a=s;if(a>=b)break;}return best;}
  int Quiet(ChessPosition p,int a,int b,int remaining){nodes++;bool check=p.IsInCheck(p.Turn);int stand=Eval(p)*(p.Turn==Side.White?1:-1);if(!check){if(stand>=b)return b;if(stand>a)a=stand;}if(remaining<=0)return stand;var ms=p.GetLegalMoves();if(!check)ms.RemoveAll(m=>p[m.To]==0&&m.Promotion==PieceKind.None);Order(p,ms);foreach(var m in ms){var c=p.Clone();c.ApplyUnchecked(m);int s=-Quiet(c,-b,-a,remaining-1);if(s>=b)return b;if(s>a)a=s;}return a;}
  static int Eval(ChessPosition p){int s=0;for(int q=0;q<64;q++){int v=p[q];if(v==0)continue;int sign=System.Math.Sign(v),k=System.Math.Abs(v),f=ChessMove.File(q),r=ChessMove.Rank(q),rr=sign>0?r:7-r,center=6-(System.Math.Abs(3-f)+System.Math.Abs(3-r));int pos=k==1?rr*7+center*2:k==2||k==3?center*8:k==5?center*2:k==6?-center*3:0;s+=sign*(Values[k]+pos);}return s;}
  static void Order(ChessPosition p,List<ChessMove> ms)=>ms.Sort((x,y)=>Score(p,y).CompareTo(Score(p,x)));
  static int Score(ChessPosition p,ChessMove m){int t=System.Math.Abs(p[m.To]),a=System.Math.Abs(p[m.From]);return (t==0?0:10000+Values[t]-Values[a]/10)+(m.Promotion==PieceKind.None?0:Values[(int)m.Promotion]+8000)+(System.Math.Abs(p[m.From])==1&&m.To==p.EnPassantSquare?10000:0);}
 }
}