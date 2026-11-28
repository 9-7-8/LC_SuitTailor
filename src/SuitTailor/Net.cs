using System;
using System.Collections.Generic;
using System.Linq;
using Unity.Collections;
using Unity.Netcode;

namespace SuitTailor
{
    /// <summary>Shares everyone's worn design. Each player tells the host their share code; the host keeps the table
    /// and passes each change on to everyone (and the whole table to anyone who joins). A player without the mod just
    /// never sends one, and is drawn in the default design by those who have it.</summary>
    internal static class Net
    {
        const string MMine = "SuitTailor.Mine", MTable = "SuitTailor.Table";
        static readonly Dictionary<ulong, string> table = new Dictionary<ulong, string>();
        static readonly Dictionary<ulong, Design> parsed = new Dictionary<ulong, Design>();
        static NetworkManager NM => NetworkManager.Singleton;
        static bool IsHost => NM != null && NM.IsServer;
        static bool hooked;

        public static void Init()
        {
            var cm = NM?.CustomMessagingManager;
            if (cm == null) return;
            table.Clear(); parsed.Clear();
            cm.UnregisterNamedMessageHandler(MMine);
            cm.UnregisterNamedMessageHandler(MTable);
            cm.RegisterNamedMessageHandler(MMine, (sender, r) =>
            {
                if (!IsHost) return;
                r.ReadValueSafe(out string code);
                Set(sender, code);
                Broadcast($"{sender}={code}");
            });
            cm.RegisterNamedMessageHandler(MTable, (sender, r) =>
            {
                if (IsHost) return;
                r.ReadValueSafe(out string s);
                foreach (var entry in s.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries))
                {
                    var kv = entry.Split('=');
                    if (kv.Length == 2 && ulong.TryParse(kv[0], out var id)) Set(id, kv[1]);
                }
            });
            NM.OnClientConnectedCallback -= OnConnected;
            NM.OnClientConnectedCallback += OnConnected;
            NM.OnClientDisconnectCallback -= OnDisconnected;
            NM.OnClientDisconnectCallback += OnDisconnected;
            if (!hooked) { Library.WornChanged += SendMine; hooked = true; }
            SendMine();
        }

        static void OnConnected(ulong client)
        {
            if (!IsHost || client == NM.LocalClientId) return;
            var all = string.Join(";", table.Select(kv => $"{kv.Key}={kv.Value}"));
            if (all.Length > 0) Write(MTable, all, w => NM.CustomMessagingManager.SendNamedMessage(MTable, client, w, NetworkDelivery.ReliableFragmentedSequenced));
        }

        static void OnDisconnected(ulong client)
        {
            if (IsHost) { table.Remove(client); parsed.Remove(client); }
        }

        /// <summary>Tells everyone what this player wears (the host just records it and passes it on).</summary>
        public static void SendMine()
        {
            if (NM == null || !NM.IsListening || Library.Worn == null) return;
            var code = Library.Worn.ToCode();
            if (IsHost)
            {
                Set(NM.LocalClientId, code);
                Broadcast($"{NM.LocalClientId}={code}");
            }
            else
                Write(MMine, code, w => NM.CustomMessagingManager.SendNamedMessage(MMine, NetworkManager.ServerClientId, w, NetworkDelivery.ReliableFragmentedSequenced));
        }

        static void Broadcast(string entries)
        {
            foreach (var c in NM.ConnectedClientsIds)
                if (c != NM.LocalClientId)
                    Write(MTable, entries, w => NM.CustomMessagingManager.SendNamedMessage(MTable, c, w, NetworkDelivery.ReliableFragmentedSequenced));
        }

        static void Set(ulong client, string code)
        {
            if (code == null || code.Length > 200 || !Design.TryParse(code, out var d)) return;
            table[client] = code;
            parsed[client] = d;
            var sor = StartOfRound.Instance;
            if (sor == null) return;
            foreach (var p in sor.allPlayerScripts)
                if (p != null && p.actualClientId == client && (p.isPlayerControlled || p.isPlayerDead)
                    && p != GameNetworkManager.Instance?.localPlayerController)
                    Suits.Apply(p);
        }

        public static Design DesignOf(ulong client) => parsed.TryGetValue(client, out var d) ? d : null;

        static void Write(string name, string payload, Action<FastBufferWriter> send)
        {
            using (var w = new FastBufferWriter(FastBufferWriter.GetWriteSize(payload) + 16, Allocator.Temp, 1 << 16))
            {
                w.WriteValueSafe(payload);
                send(w);
            }
        }
    }
}
