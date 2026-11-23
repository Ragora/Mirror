using System;
using UnityEngine;

namespace Mirror
{
    public static class NetworkCallbacks
    {
        // Spawn callback handling; used for network references.
        public static Action<uint, GameObject> OnSpawned;
        public static Action<uint> OnDespawned;
    }
}
