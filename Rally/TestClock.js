var root={},game='CodemastersDirtRally2',stage='A',cue='',length=5000,lap,meters,reported;
var completed=0,testNow=0,stamp=0,speed=0,state=0,finishRoot={};
function finish(root){__FINISH__}
function timespantoseconds(t){return t;}
function $prop(k){
 switch(k){
 case 'CurrentLapTime':return lap;
 case 'variable.StageFinish':return state;
 case 'DataCorePlugin.GameRawData.CompletedLapsInRace':return completed;
 case 'DataCorePlugin.GameRawData.LapTime':return lap;
 case 'DataCorePlugin.GameRawData.Time':return stamp;
 case 'SpeedKmh':return speed;
 case 'DataCorePlugin.CurrentGame':return game;
 case 'DataCorePlugin.GameRawData.TrackLength':return length;
 case 'DataCorePlugin.GameRawData.LapDistance':return meters;
 case 'DataCorePlugin.GameRawData.PreviousLapTime':return reported;
 case 'TrackNameWithConfig':return stage;
 case 'ApexFuel.RallyStart':return cue;
 }
}
function clock(){__CLOCK__}
function test(t,m,expected,last){
 lap=t;meters=m;reported=last;
 state=finish(finishRoot);var actual=clock();
 if(actual!==expected)throw Error([t,m,expected,actual].join(' / '));
}
test(0,0,'0:00.00');test(10,0,'0:10.00');
test(132.239,3050,'2:12.23');test(0,0,'0:00.00');
test(199.995,4999,'3:19.99');test(0,5001,'3:19.99',180);
test(0,5010,'3:20.01',200.012);test(0,5100,'3:20.01');
test(0,0,'0:00.00');
test(205.7,4998,'3:25.70');test(0,0,'3:25.70');
cue='5';test(0,0,'0:00.00');cue='';
test(210.5,4994,'3:30.50');stage='B';test(0,0,'0:00.00');
test(201,4998,'3:21.00');length=4200;test(0,0,'0:00.00');
test(210,4192,'3:30.00');test(0,4201,'3:30.00');test(.121,1,'0:00.12');
test(200,4200,'3:20.00');game='EAWRC23';test(0,4200,'0:00.00');
test(132.239,3000,'2:12.23');

// Join after the finish with no pre-line sample. Use the recorded telemetry,
// then a synthetic update to prove we accept corrections without guessing one.
game='CodemastersDirtRally2';length=16205.26;completed=1;stamp=446.7287;speed=194;
function checkState(expected){if(state!==expected)throw Error('StageFinish '+state+' expected '+expected);}
root={};finishRoot={};
test(0,16205.39,'7:32.02',452.02948);checkState(1);
testNow=150;stamp+=0.15;test(0,16215,'7:32.02');checkState(1);
testNow=600;test(0,16215,'7:32.02',452.02948);checkState(2);
stamp+=0.5;test(0,16230,'7:37.02',457.02948);checkState(1);
speed=0;stamp+=1;test(0,16340,'7:37.02');checkState(2);
speed=8;stamp+=1;test(0,16343,'7:37.02');checkState(2);
completed=0;test(0,-2,'0:00.00',452.02948);checkState(0);
test(10,0,'0:10.00');checkState(0);
test(430,15800,'7:10.00');
completed=1;test(0,16206,'7:32.02',452.02948);checkState(1);
test(1,1,'0:01.00',452.02948);checkState(0);
game='EAWRC23';test(0,16206,'0:00.00',452.02948);checkState(-1);
game='CodemastersDirtRally2';root={};test(0,16206,'--:--.--');checkState(1);
test(0,16206,'7:32.02',452.02948);
