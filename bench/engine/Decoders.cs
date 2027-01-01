// bench only: the music decoders the engine names, never called here
using System; using System.Collections.Generic; using System.IO;
namespace Concentus { public interface IOpusDecoder { int Decode(ReadOnlySpan<byte> a, Span<short> b, int c, bool d=false); void ResetState(); }
 public static class OpusCodecFactory { public static bool AttemptToUseNativeLibrary; public static IOpusDecoder CreateDecoder(int a,int b)=>null; } }
namespace Concentus.Oggfile { public class OpusTags { public Dictionary<string,string> Fields; } public class OpusOggReadStream { public OpusOggReadStream(IOpusDecoder d, Stream s){} public OpusTags Tags; public long GranuleCount; public bool HasNextPacket; public short[] DecodeNextPacket()=>null; } }
namespace NVorbis { public class T { public string GetTagSingle(string k,bool b)=>null; } public class VorbisReader:IDisposable { public VorbisReader(string p){} public int Channels,SampleRate; public T Tags; public long SamplePosition; public int ReadSamples(float[] b,int o,int n)=>0; public void SeekTo(long f){} public void Dispose(){} } }
namespace NLayer { public class MpegFile:IDisposable { public MpegFile(string p){} public int Channels,SampleRate; public TimeSpan Time; public int ReadSamples(float[] b,int o,int n)=>0; public void Dispose(){} } }
