var root={},game='CodemastersDirtRally2',stage='A',cue='',length=5000,lap,meters,reported;
function timespantoseconds(t){return t;}
function $prop(k){
 switch(k){
 case 'CurrentLapTime':return lap;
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
 var actual=clock();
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
