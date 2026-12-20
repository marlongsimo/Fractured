#include <initializer_list>
#include "../Source/Tide/SurgeCycle.h"
#include <cassert>
#include <cstdio>
using C=TideSurge::Cycle;
int main(){
 auto ignore=[](C::Stage,float){};
 for(int fps:{15,30,60,144})for(int n=0;n<=5;++n)for(bool fast:{true,false}){
  C x;x.Count=n;int inserts=0;int last=n;
  assert(x.reload(fast)==(n<5));
  for(int i=0;i<fps*5;i++){
   x.advance(1.f/fps,ignore);
   assert(x.Count>=last&&x.Count<=last+1&&x.Count<=5);
   if(x.Count>last)++inserts;
   last=x.Count;
  }
  assert(inserts==5-n&&x.Count==5&&x.Phase==C::Ready);
 }
 C x;
 for(int i=0;i<5;i++){
  assert(x.fire());assert(!x.fire());x.advance(.21f,ignore);
  assert(x.Phase==C::Rack&&!x.fire());x.advance(.53f,ignore);
 }
 assert(!x.Count&&x.Phase==C::Insert&&!x.fire());
 x.advance(.41f,ignore);assert(x.Count==0);x.advance(.04f,ignore);assert(x.Count==1);
 assert(x.fire()&&x.Count==0);x.advance(4,ignore);assert(x.Count==5&&x.Phase==C::Ready);
 x.fire();x.advance(.75f,ignore);x.fire();assert(x.reload(false));x.advance(.76f,ignore);assert(x.Count==3);
 x.advance(.44f,ignore);assert(x.Count==4);x.advance(.6f,ignore);assert(x.Count==5);
 x.advance(20,ignore);assert(x.Count==5&&!x.reload(false));
 puts("PASS 48 reload scenarios; five shot/pump locks; empty auto-fill; 3+2; queued reload; interrupt; no overfill.");
}
