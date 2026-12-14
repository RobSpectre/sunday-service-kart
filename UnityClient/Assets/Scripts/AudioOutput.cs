using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;

namespace SundayServiceKart
{
    // Attach to the listener alone, after the game's sources have been mixed.
    // The default path leaves Unity's original stream completely untouched.
    sealed class AudioOutput : MonoBehaviour
    {
        const string Preference = "speakerDevice";
        readonly List<string> names = new List<string> { "System default" };
        readonly object gate = new object();
        Device output;
        int selected, rate;
        short[] pcm;
        volatile bool failed;
        bool unavailable;
        float refreshAt;
        public string Label => unavailable ? "Unavailable (default)" : names[selected];

        void Start() => Refresh();

        void Update()
        {
            if(failed || (output!=null && Time.unscaledTime>=refreshAt)) Refresh();
        }

        public void Refresh()
        {
            refreshAt=Time.unscaledTime+4;
            string previous=names[selected];
            names.Clear();
            names.Add("System default");
            try { Device.List(names); }
            catch(Exception e) { Debug.LogWarning("Audio enumeration failed. "+e.Message); }
            string saved=PlayerPrefs.GetString(Preference,"");
            int index=names.IndexOf(saved);
            if(index<=0 || failed)
            {
                Select(0);
                unavailable=saved.Length>0;
            }
            else if(output==null || previous!=saved || rate!=AudioSettings.outputSampleRate) Select(index);
            else selected=index;
        }

        public void Cycle(int direction)
        {
            int next=unavailable?0:(selected+direction+names.Count)%names.Count;
            Select(next);
            PlayerPrefs.SetString(Preference,selected==0?"":names[selected]);
        }

        void Select(int index)
        {
            Close();
            unavailable=failed=false;
            if(index==0)return;
            rate=AudioSettings.outputSampleRate;
            AudioSettings.GetDSPBufferSize(out int frames,out _);
            pcm=new short[frames*2];
            var candidate=new Device();
            try
            {
                candidate.Open(index-1,names[index],rate,frames);
                lock(gate)output=candidate;
                selected=index;
            }
            catch(Exception e)
            {
                candidate.Dispose();
                unavailable=true;
                Debug.LogWarning("Using system audio. "+e.Message);
            }
        }

        void OnAudioFilterRead(float[] data,int channels)
        {
            lock(gate)
            {
                if(output==null || failed)return;
                if(channels!=2 || data.Length!=pcm.Length) { failed=true;return; }
                for(int i=0;i<data.Length;i++)
                    pcm[i]=(short)(Math.Max(-1f,Math.Min(1f,data[i]))*32767);
                // Silence the default device only if the alternate stream
                // accepted the mix. Fall back immediately on disconnect.
                try
                {
                    if(output.Write(pcm))Array.Clear(data,0,data.Length);
                    else failed=true;
                }
                catch(Exception) { failed=true; }
            }
        }

        void Close()
        {
            Device old;
            lock(gate){old=output;output=null;}
            old?.Dispose();
            selected=0;
        }

        void OnDestroy() => Close();

        sealed class Device : IDisposable
        {
            const int Depth=4;
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            // WAVE_MAPPER would route to the default. Use the specific device
            // index and recycle prepared buffers after the mixer returns them.
            [StructLayout(LayoutKind.Sequential,Pack=2)]
            struct Format
            {
                public ushort type,channels;
                public uint rate,bytesPerSecond;
                public ushort align,bits,extra;
            }
            [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]
            struct Caps
            {
                public ushort manufacturer,product;
                public uint version;
                [MarshalAs(UnmanagedType.ByValTStr,SizeConst=32)] public string name;
                public uint formats;
                public ushort channels,reserved;
                public uint support;
            }
            [StructLayout(LayoutKind.Sequential)]
            struct Header
            {
                public IntPtr data;
                public uint length,recorded;
                public UIntPtr user;
                public uint flags,loops;
                public IntPtr next,reserved;
            }
            const string Lib="winmm.dll";
            [DllImport(Lib)] static extern uint waveOutGetNumDevs();
            [DllImport(Lib,CharSet=CharSet.Unicode)] static extern int waveOutGetDevCaps(UIntPtr id,out Caps caps,int size);
            [DllImport(Lib)] static extern int waveOutOpen(out IntPtr h,uint id,ref Format fmt,IntPtr callback,IntPtr state,uint flags);
            [DllImport(Lib)] static extern int waveOutPrepareHeader(IntPtr h,IntPtr ptr,int size);
            [DllImport(Lib)] static extern int waveOutWrite(IntPtr h,IntPtr ptr,int size);
            [DllImport(Lib)] static extern int waveOutUnprepareHeader(IntPtr h,IntPtr ptr,int size);
            [DllImport(Lib)] static extern int waveOutReset(IntPtr h);
            [DllImport(Lib)] static extern int waveOutClose(IntPtr h);
            static readonly int Size=Marshal.SizeOf<Header>();
            static readonly int Flags=Marshal.OffsetOf<Header>("flags").ToInt32();
            readonly IntPtr[] blocks=new IntPtr[Depth];
            IntPtr handle;
            int cursor;
            public static void List(List<string> devices)
            {
                uint count=waveOutGetNumDevs();
                for(uint i=0;i<count;i++)
                {
                    if(waveOutGetDevCaps((UIntPtr)i,out var caps,Marshal.SizeOf<Caps>())!=0)
                        throw new InvalidOperationException("Audio device list changed");
                    string label=caps.name;
                    if(devices.Contains(label))label+=" #"+(i+1);
                    devices.Add(label);
                }
            }
            public void Open(int index,string name,int hz,int frames)
            {
                var fmt=new Format { type=1,channels=2,rate=(uint)hz,bytesPerSecond=(uint)hz*4,align=4,bits=16 };
                if(waveOutOpen(out handle,(uint)index,ref fmt,IntPtr.Zero,IntPtr.Zero,0)!=0)
                    throw new InvalidOperationException("Cannot open "+name);
                for(int i=0;i<Depth;i++)
                {
                    var p=blocks[i]=Marshal.AllocHGlobal(Size+4*frames);
                    Marshal.StructureToPtr(new Header { data=p+Size,length=(uint)frames*4 },p,false);
                    if(waveOutPrepareHeader(handle,p,Size)!=0)throw new InvalidOperationException("Cannot prepare audio buffer");
                }
            }
            public bool Write(short[] data)
            {
                var p=blocks[cursor];
                if((Marshal.ReadInt32(p,Flags)&16)!=0)return true; // WHDR_INQUEUE
                Marshal.Copy(data,0,p+Size,data.Length);
                cursor=(cursor+1)%Depth;
                return waveOutWrite(handle,p,Size)==0;
            }
            public void Dispose()
            {
                if(handle==IntPtr.Zero)return;
                waveOutReset(handle);
                foreach(var p in blocks)if(p!=IntPtr.Zero)
                {
                    waveOutUnprepareHeader(handle,p,Size);
                    Marshal.FreeHGlobal(p);
                }
                waveOutClose(handle);
            }
#else
#if UNITY_STANDALONE_OSX || UNITY_EDITOR_OSX
            const string Lib="/System/Library/Frameworks/OpenAL.framework/OpenAL";
#else
            const string Lib="libopenal.so.1";
#endif
            [DllImport(Lib)] static extern IntPtr alcGetString(IntPtr device,int key);
            [DllImport(Lib)] static extern byte alcIsExtensionPresent(IntPtr device,string name);
            [DllImport(Lib)] static extern IntPtr alcOpenDevice(string name);
            [DllImport(Lib)] static extern byte alcCloseDevice(IntPtr device);
            [DllImport(Lib)] static extern IntPtr alcCreateContext(IntPtr device,IntPtr attrs);
            [DllImport(Lib)] static extern byte alcMakeContextCurrent(IntPtr context);
            [DllImport(Lib)] static extern void alcDestroyContext(IntPtr context);
            [DllImport(Lib)] static extern void alGenSources(int count,out uint source);
            [DllImport(Lib)] static extern void alSourcePlay(uint source);
            [DllImport(Lib)] static extern void alGetSourcei(uint source,int key,out int value);
            [DllImport(Lib)] static extern void alGenBuffers(int count,uint[] buffers);
            [DllImport(Lib)] static extern void alBufferData(uint id,int format,short[] data,int length,int hz);
            [DllImport(Lib)] static extern void alSourceQueueBuffers(uint source,int count,ref uint buffer);
            [DllImport(Lib)] static extern void alSourceUnqueueBuffers(uint source,int count,out uint buffer);
            [DllImport(Lib)] static extern int alGetError();
            IntPtr device,context;
            uint source;
            readonly uint[] free=new uint[Depth];
            int available,hz;
            public static void List(List<string> devices)
            {
                bool all=alcIsExtensionPresent(IntPtr.Zero,"ALC_ENUMERATE_ALL_EXT")!=0;
                if(!all && alcIsExtensionPresent(IntPtr.Zero,"ALC_ENUMERATION_EXT")==0)return;
                var ptr=alcGetString(IntPtr.Zero,all?0x1013:0x1005);
                while(ptr!=IntPtr.Zero && Marshal.ReadByte(ptr)!=0)
                {
                    string name=Marshal.PtrToStringAnsi(ptr);
                    devices.Add(name);
                    ptr+=System.Text.Encoding.UTF8.GetByteCount(name)+1;
                }
            }
            public void Open(int index,string name,int rate,int frames)
            {
                hz=rate;
                device=alcOpenDevice(name);
                if(device==IntPtr.Zero || (context=alcCreateContext(device,IntPtr.Zero))==IntPtr.Zero ||
                    alcMakeContextCurrent(context)==0)throw new InvalidOperationException("Cannot open "+name);
                alGenSources(1,out source);
                alGenBuffers(Depth,free);
                available=Depth;
                if(alGetError()!=0)throw new InvalidOperationException("Cannot prepare audio buffers");
            }
            public bool Write(short[] data)
            {
                alGetSourcei(source,0x1016,out int processed); // AL_BUFFERS_PROCESSED
                while(processed-->0 && available<Depth)
                    alSourceUnqueueBuffers(source,1,out free[available++]);
                if(available==0)return alGetError()==0;
                uint id=free[--available];
                alBufferData(id,0x1103,data,data.Length*2,hz); // AL_FORMAT_STEREO16
                alSourceQueueBuffers(source,1,ref id);
                alGetSourcei(source,0x1010,out int state);
                if(state!=0x1012)alSourcePlay(source);
                return alGetError()==0;
            }
            public void Dispose()
            {
                if(context!=IntPtr.Zero)
                {
                    alcMakeContextCurrent(IntPtr.Zero);
                    alcDestroyContext(context);
                }
                if(device!=IntPtr.Zero)alcCloseDevice(device);
            }
#endif
        }
    }
}
