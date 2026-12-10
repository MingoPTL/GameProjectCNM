using System;
using System.IO;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;

namespace ForestSurvival
{
    // Version 3 sends controls and images independently. Each side retains only its newest unsent frame.
    internal sealed class LanLiveStream
    {
        public const byte Version = 3;
        public const int HeaderSize = 12;
        public const int MagazineSize = 24;
        public const byte Fire = 1, Run = 2, Aim = 4, Jump = 8, Reload = 16, Light = 32;
        const byte Presses = Fire | Jump | Reload | Light;
        readonly NetworkStream stream;
        readonly CancellationTokenSource stop = new CancellationTokenSource();
        readonly SemaphoreSlim ready = new SemaphoreSlim(0, 1);
        readonly object gate = new object();
        Frame outgoing;
        Frame incoming;
        long input;
        int pendingPresses;

        public sealed class Frame
        {
            public readonly byte[] Header, Jpeg;
            public Frame(byte[] header, byte[] jpeg) { Header = header; Jpeg = jpeg; }
        }

        public LanLiveStream(NetworkStream stream) { this.stream = stream; }

        public void Publish(Frame frame)
        {
            lock (gate)
            {
                bool empty = outgoing == null;
                outgoing = frame;
                if (empty) ready.Release();
            }
        }

        public void SetInput(byte[] packet)
        {
            long packed = 0;
            for (int i = 0; i < packet.Length; i++) packed |= (long)packet[i] << (i * 8);
            Interlocked.Exchange(ref input, packed);
            int oldPresses, newPresses;
            do
            {
                oldPresses = Volatile.Read(ref pendingPresses);
                newPresses = oldPresses | (packet[5] & Presses);
            }
            while (Interlocked.CompareExchange(ref pendingPresses, newPresses, oldPresses) != oldPresses);
        }

        public bool TakeInput(byte[] packet)
        {
            long packed = Interlocked.Exchange(ref input, 0);
            if (packed == 0) return false;
            for (int i = 0; i < packet.Length; i++) packet[i] = (byte)(packed >> (i * 8));
            packet[5] |= (byte)Interlocked.Exchange(ref pendingPresses, 0);
            return true;
        }

        public Frame TakeFrame() => Interlocked.Exchange(ref incoming, null);

        public async Task ReceiveInputs()
        {
            var packet = new byte[6];
            while (!stop.IsCancellationRequested)
            {
                await Read(stream, packet).ConfigureAwait(false);
                if (packet[0] != Version) throw new IOException("LAN input version changed");
                SetInput(packet);
            }
        }

        public async Task SendFrames()
        {
            while (!stop.IsCancellationRequested)
            {
                await ready.WaitAsync(stop.Token).ConfigureAwait(false);
                Frame frame;
                lock (gate)
                {
                    frame = outgoing;
                    outgoing = null;
                }
                await stream.WriteAsync(frame.Header, 0, frame.Header.Length, stop.Token).ConfigureAwait(false);
                await stream.WriteAsync(frame.Jpeg, 0, frame.Jpeg.Length, stop.Token).ConfigureAwait(false);
            }
        }

        public async Task ReceiveFrames(int maxBytes)
        {
            while (!stop.IsCancellationRequested)
            {
                var header = new byte[HeaderSize];
                await Read(stream, header).ConfigureAwait(false);
                int length = BitConverter.ToInt32(header, 0);
                if (length <= 0 || length > maxBytes) throw new IOException("Invalid LAN frame length");
                var jpeg = new byte[length];
                await Read(stream, jpeg).ConfigureAwait(false);
                Interlocked.Exchange(ref incoming, new Frame(header, jpeg));
            }
        }

        public Task SendInput(byte[] packet) => stream.WriteAsync(packet, 0, packet.Length, stop.Token);
        public void Stop() => stop.Cancel();

        public static async Task Read(NetworkStream stream, byte[] buffer)
        {
            int offset = 0;
            while (offset < buffer.Length)
            {
                int count = await stream.ReadAsync(buffer, offset, buffer.Length - offset).ConfigureAwait(false);
                if (count == 0) throw new EndOfStreamException("Peer disconnected");
                offset += count;
            }
        }
    }
}
