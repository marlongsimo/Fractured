#include "TideTests.h"
#if WITH_DEV_AUTOMATION_TESTS
#include "Misc/AutomationTest.h"
IMPLEMENT_SIMPLE_AUTOMATION_TEST(FTideRulesTest,"Tide.Echo.WallRepair",
 EAutomationTestFlags::EditorContext | EAutomationTestFlags::EngineFilter);
bool FTideRulesTest::RunTest(const FString& Parameters){
 Tide::Rules Session;
 const int I=Tide::find("Panel751");
 TestTrue(TEXT("A panel present"),I>=0); if(I<0)return false;
 auto Free=[](int,double,double){return false;};
 for(int N=0;N<3;N++)Session.hit(I,25,8,7);
 TestFalse(TEXT("Three hits hold"),Session.states[I].broken);
 Session.hit(I,25,8,7);
 TestTrue(TEXT("Fourth creates Echo"),Session.states[I].echo);
 Session.plan(false,Free);Session.commit(Free);
 TestTrue(TEXT("Passage survives"),Session.states[I].tile[120]==100);
 Session.plan(false,Free);Session.vote(0,I);Session.commit(Free);
 TestEqual(TEXT("Repair price"),Session.credits[0],65);
 TestFalse(TEXT("Closed"),Session.states[I].broken);
 return true;
}
#endif
