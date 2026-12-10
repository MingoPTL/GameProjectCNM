using System;
using System.Collections.Generic;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using UnityEngine;

namespace ForestSurvival
{
    // Discovery only. The game and the standalone Android companion still use TCP.
    internal sealed class LanRoomDiscovery : IDisposable
    {
        const int DiscoveryPort = 27817;
        static readonly byte[] Query = Encoding.ASCII.GetBytes("BLOODWOOD_LAN_FIND_1");
        static readonly byte[] Reply = Encoding.ASCII.GetBytes("BLOODWOOD_LAN_ROOM_1");
        readonly UdpClient udp;
        readonly bool hosting;
        readonly HashSet<IPAddress> broadcasts = new HashSet<IPAddress> { IPAddress.Broadcast };
        readonly Dictionary<IPAddress, float> rooms = new Dictionary<IPAddress, float>();
        readonly List<IPAddress> expired = new List<IPAddress>();
        float nextSearch;
        public readonly List<IPAddress> LocalAddresses = new List<IPAddress>();
        public IEnumerable<IPAddress> Rooms => rooms.Keys;

        public LanRoomDiscovery(bool hosting)
        {
            this.hosting = hosting;
            RefreshInterfaces();
            udp = new UdpClient(hosting ? DiscoveryPort : 0, AddressFamily.InterNetwork);
            if (!hosting) udp.EnableBroadcast = true;
        }

        void RefreshInterfaces()
        {
            LocalAddresses.Clear();
            broadcasts.Clear();
            broadcasts.Add(IPAddress.Broadcast);
            try
            {
                foreach (var adapter in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (adapter.NetworkInterfaceType == NetworkInterfaceType.Loopback ||
                        adapter.NetworkInterfaceType == NetworkInterfaceType.Tunnel ||
                        adapter.NetworkInterfaceType == NetworkInterfaceType.Ppp ||
                        adapter.OperationalStatus == OperationalStatus.Down) continue;
                    foreach (var address in adapter.GetIPProperties().UnicastAddresses)
                    {
                        var ip = address.Address;
                        if (ip.AddressFamily != AddressFamily.InterNetwork || IPAddress.IsLoopback(ip)) continue;
                        var mask = address.IPv4Mask?.GetAddressBytes();
                        var bytes = ip.GetAddressBytes();
                        if (bytes[0] == 169 && bytes[1] == 254) continue;
                        if (!LocalAddresses.Contains(ip)) LocalAddresses.Add(ip);
                        if (mask == null || mask.Length != bytes.Length) continue;
                        for (int i = 0; i < bytes.Length; i++) bytes[i] |= (byte)~mask[i];
                        var broadcast = new IPAddress(bytes);
                        if (!broadcast.Equals(ip)) broadcasts.Add(broadcast);
                    }
                }
            }
            catch (Exception e) when (e is NetworkInformationException || e is NotSupportedException || e is SocketException)
            {
                Debug.LogWarning("LAN interface lookup: " + e.Message);
            }
        }

        public void Tick(float now)
        {
            if (now >= nextSearch)
            {
                nextSearch = now + 2f;
                RefreshInterfaces();
                if (!hosting)
                {
                    foreach (var broadcast in broadcasts)
                        Send(Query, new IPEndPoint(broadcast, DiscoveryPort));
                    expired.Clear();
                    foreach (var room in rooms)
                        if (room.Value <= now) expired.Add(room.Key);
                    foreach (var ip in expired) rooms.Remove(ip);
                }
            }

            var peer = new IPEndPoint(IPAddress.Any, 0);
            for (int i = 0; i < 16 && udp.Client.Poll(0, SelectMode.SelectRead); i++)
            {
                byte[] packet = udp.Receive(ref peer);
                if (hosting && Matches(packet, Query)) Send(Reply, peer);
                if (!hosting && peer.Port == DiscoveryPort && Matches(packet, Reply))
                    rooms[peer.Address] = now + 6f;
            }
        }

        void Send(byte[] packet, IPEndPoint peer)
        {
            try { udp.Send(packet, packet.Length, peer); }
            catch (SocketException) { /* Other interfaces and manual IP remain available. */ }
        }

        static bool Matches(byte[] packet, byte[] signature)
        {
            if (packet.Length != signature.Length) return false;
            for (int i = 0; i < packet.Length; i++)
                if (packet[i] != signature[i]) return false;
            return true;
        }

        public void Dispose() => udp.Close();
    }
}
