using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;

namespace MagicGirlLove
{
    enum MoodCue { MagicCircle, StarAppears, StarCollected, CorrosionHit, InsightComplete }

    // Each short cue has its own output buffer so a star click can mix with a cast.
    sealed class MoodCueAudio : IDisposable
    {
        const uint BufferDone=1;
        const int SampleRate=44100;
        static readonly int headerSize=Marshal.SizeOf(typeof(WaveHeader));
        static readonly int flagsOffset=Marshal.OffsetOf(typeof(WaveHeader),"Flags").ToInt32();
        readonly Dictionary<string,byte[]> samples=new Dictionary<string,byte[]>();
        readonly List<Playback> active=new List<Playback>();

        internal void Play(MoodCue cue,int volume,bool stopWithAnimation)
        {
            PlayTrack("Mood"+cue,0,volume,stopWithAnimation);
        }

        internal void PlayTrack(string name,double seconds,int volume,bool stopWithAnimation)
        {
            if(volume==0) return;
            byte[] pcm;
            if(!samples.TryGetValue(name,out pcm))
            {
                using(var stream=typeof(MoodCueAudio).Assembly.GetManifestResourceStream("action-"+name+".wav"))
                using(var reader=new BinaryReader(stream))
                {
                    // These generated WAVs have a canonical 44-byte mono PCM header.
                    stream.Position=44;
                    samples.Add(name,pcm=reader.ReadBytes((int)(stream.Length-stream.Position)));
                }
            }
            int offset=2*(int)(Math.Max(0,seconds)*SampleRate),length=pcm.Length-offset;
            if(length<=0) return;
            var format=new WaveFormat {Tag=1,Channels=1,Rate=SampleRate,BytesPerSecond=2*SampleRate,
                BlockAlign=2,BitsPerSample=16};
            IntPtr output;
            if(waveOutOpen(out output,uint.MaxValue,ref format,IntPtr.Zero,IntPtr.Zero,0)!=0) return;
            var data=Marshal.AllocHGlobal(length);
            var header=Marshal.AllocHGlobal(headerSize);
            Marshal.Copy(pcm,offset,data,length);
            Marshal.StructureToPtr(new WaveHeader {Data=data,Length=(uint)length},header,false);
            bool prepared=waveOutPrepareHeader(output,header,headerSize)==0;
            if(prepared)
            {
                SetGain(output,volume);
                if(waveOutWrite(output,header,headerSize)==0)
                {
                    active.Add(new Playback {Output=output,Header=header,Data=data,StopWithAnimation=stopWithAnimation});
                    return;
                }
                waveOutUnprepareHeader(output,header,headerSize);
            }
            waveOutClose(output);
            Marshal.FreeHGlobal(header);
            Marshal.FreeHGlobal(data);
        }

        static void SetGain(IntPtr output,int volume)
        {
            uint gain=(uint)(volume*65535/100);
            waveOutSetVolume(output,gain|(gain<<16));
        }

        internal void SetVolume(int volume)
        {
            if(volume==0) { Release(true,true);return; }
            foreach(var cue in active) SetGain(cue.Output,volume);
        }

        internal void EndAnimation() { Release(true,false); }
        internal void CollectFinished() { Release(false,false); }
        public void Dispose() { Release(true,true); }

        void Release(bool stop,bool includeIndependent)
        {
            for(int i=active.Count-1;i>=0;i--)
            {
                var cue=active[i];
                uint flags=(uint)Marshal.ReadInt32(cue.Header,flagsOffset);
                if((flags&BufferDone)==0)
                {
                    if(!stop || (!cue.StopWithAnimation && !includeIndependent)) continue;
                    waveOutReset(cue.Output);
                }
                if(waveOutUnprepareHeader(cue.Output,cue.Header,headerSize)!=0) continue;
                waveOutClose(cue.Output);
                Marshal.FreeHGlobal(cue.Header);
                Marshal.FreeHGlobal(cue.Data);
                active.RemoveAt(i);
            }
        }

        struct Playback { internal IntPtr Output,Header,Data;internal bool StopWithAnimation; }

        [StructLayout(LayoutKind.Sequential,Pack=2)]
        struct WaveFormat
        {
            internal ushort Tag,Channels;
            internal uint Rate,BytesPerSecond;
            internal ushort BlockAlign,BitsPerSample,ExtraSize;
        }
        [StructLayout(LayoutKind.Sequential)]
        struct WaveHeader
        {
            internal IntPtr Data;
            internal uint Length,Recorded;
            internal UIntPtr User;
            internal uint Flags,Loops;
            internal IntPtr Next;
            internal UIntPtr Reserved;
        }
        [DllImport("winmm.dll")] static extern uint waveOutOpen(out IntPtr output,uint device,ref WaveFormat format,IntPtr callback,IntPtr instance,uint flags);
        [DllImport("winmm.dll")] static extern uint waveOutPrepareHeader(IntPtr output,IntPtr header,int size);
        [DllImport("winmm.dll")] static extern uint waveOutWrite(IntPtr output,IntPtr header,int size);
        [DllImport("winmm.dll")] static extern uint waveOutUnprepareHeader(IntPtr output,IntPtr header,int size);
        [DllImport("winmm.dll")] static extern uint waveOutSetVolume(IntPtr output,uint gain);
        [DllImport("winmm.dll")] static extern uint waveOutReset(IntPtr output);
        [DllImport("winmm.dll")] static extern uint waveOutClose(IntPtr output);
    }
}
