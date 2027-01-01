"""Extract only the channels required by the Daytona regression test from SimHub FF01."""
import sys,json,re,zlib,struct
f=open(sys.argv[1],'rb')
assert f.read(4)==b'FF01'
f.seek(5)
f.seek(9+int.from_bytes(f.read(4),'little'))
out=open(sys.argv[2],'w')
keys='SessionTimeTotal Engine0_RPM SessionTime SessionTick SessionState SessionFlags SessionTimeRemain SessionLapsRemainEx SessionLapsTotal IsOnTrack PlayerTrackSurface PlayerCarInPitStall PlayerCarPitSvStatus OnPitRoad PaceMode PaceFormUp PaceMaintainSpeed Gear RPM PlayerCarSLFirstRPM PlayerCarSLShiftRPM PlayerCarSLLastRPM PlayerCarSLBlinkRPM Lap LapCompleted LapDistPct RaceLaps LapBestLapTime LapLastLapTime Speed TrackTempCrew AirTemp PitsOpen PitstopActive EngineWarnings dcBrakeBias WaterTemp OilTemp OilPress FuelLevel PlayerCarMyIncidentCount PlayerCarPosition Throttle Brake'.split()
c=pic=0;prev=-1;info={}
while True:
 h=f.read(5)
 if len(h)!=5:break
 k,n=struct.unpack('<BI',h)
 if k==2:pic+=1;f.seek(n,1);continue
 assert k==1
 a=json.loads(zlib.decompress(f.read(n),-15));t=json.loads(a['Telemetry'])
 if a['SessionDataInfoUpdate']!=prev:
  prev=a['SessionDataInfoUpdate']
  info={key:val for key,val in re.findall(r'^ +(FrontBrakeBias|DriverCarGearNumForward|DriverCarRedLine|DriverCarSLShiftRPM|DriverPitTrkPct|TrackPitSpeedLimit|TrackLength): ([^\r\n]+)',a['SessionDataRaw'],re.M)}
 print(json.dumps({**{key:t.get(key) for key in keys},**info}),file=out);c+=1
print(c,pic,f.tell(),"bytes")
