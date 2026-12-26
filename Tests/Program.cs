using ChessBattlefield.Core;using ChessBattlefield.AI;
static class Tests{
 static int n;static void A(bool v,string s){n++;if(!v)throw new Exception("FAILED: "+s);Console.WriteLine("PASS "+s);}
 static long Perft(ChessPosition p,int d){if(d==0)return 1;long n=0;foreach(var m in p.GetLegalMoves()){var c=p.Clone();c.ApplyUnchecked(m);n+=Perft(c,d-1);}return n;}
 static void Main(){
 var p=new ChessPosition();A(Perft(p,1)==20,"perft start depth 1");A(Perft(p,2)==400,"perft start depth 2");A(Perft(p,3)==8902,"perft start depth 3");
 foreach(var u in new[]{"e2e4","e7e5","g1f3","b8c6","f1b5"}){var m=p.GetLegalMoves().Find(x=>x.ToString()==u);A(p.TryMakeMove(m),"opening "+u);}
 p.LoadFen("r3k2r/8/8/8/8/8/8/R3K2R w KQkq - 0 1");var ms=p.GetLegalMoves();A(ms.Exists(x=>x.ToString()=="e1g1")&&ms.Exists(x=>x.ToString()=="e1c1"),"both castles generated");A(p.TryMakeMove(ms.Find(x=>x.ToString()=="e1g1")),"castle executes");A(p[5,0]==4&&p[6,0]==6,"rook and king relocated");
 p.LoadFen("4k3/8/8/3pP3/8/8/8/4K3 w - d6 0 1");A(p.GetLegalMoves().Exists(x=>x.ToString()=="e5d6"),"en passant generated");A(p.TryMakeMove(p.GetLegalMoves().Find(x=>x.ToString()=="e5d6")),"en passant executes");A(p[3,4]==0&&p[3,5]==1,"en passant removes pawn");
 p.LoadFen("7k/P7/8/8/8/8/8/7K w - - 0 1");ms=p.GetLegalMoves();A(ms.Exists(x=>x.ToString()=="a7a8q")&&ms.Exists(x=>x.ToString()=="a7a8n"),"promotion choices");A(p.TryMakeMove(ms.Find(x=>x.ToString()=="a7a8n"))&&p[0,7]==2,"underpromotion executes");
 p.LoadFen("7k/6Q1/6K1/8/8/8/8/8 b - - 0 1");A(p.IsCheckmate(),"checkmate");p.LoadFen("7k/5Q2/6K1/8/8/8/8/8 b - - 0 1");A(p.IsStalemate(),"stalemate");
 p.SetInitial();var ai=new ChessAi();var best=ai.FindBestMove(p,2);A(p.GetLegalMoves().Contains(best),"AI returns legal move");A(ai.LastNodes>0,"AI search ran");Console.WriteLine("ALL TESTS PASSED: "+n);
}}