// Copyright (c) 2026 Draconic Entity

using System;
using UnityEngine;

namespace Mirror
{
    /// <summary>
    /// Simple wrapper for type safe network references in sync list types. Entries can be invalid on client
    /// until the associated object is spawned or becomes relevant.
    /// </summary>
    public sealed record NetworkReference
    {
        public uint? NetworkID;

        public NetworkIdentity GetReferencedNetworkIdentity()
        {
            // Nothing to read
            if (!NetworkID.HasValue) { return null; }

            if (NetworkServer.active)
            {
                if (NetworkServer.spawned.TryGetValue(NetworkID.Value, out NetworkIdentity spawned))
                {
                    return spawned;
                }
            }
            else
            {
                if (NetworkClient.spawned.TryGetValue(NetworkID.Value, out NetworkIdentity spawned))
                {
                    return spawned;
                }
            }

            return null;
        }
    }

    /// <summary>
    /// Specialized type explicitly representing a reference to a game object in a networked context. Intended
    /// for referencing objects whose interest is typically going to be the same state in all cases.
    /// </summary>
    public class NetworkGameObjectReference : SyncObject
    {
        protected uint? NetworkID;

        [NonSerialized]
        public Action<GameObject> OnSpawned;

        [NonSerialized]
        public Action OnCleared;

        public NetworkGameObjectReference()
        {
            NetworkCallbacks.OnSpawned += HandleSpawned;
        }

        ~NetworkGameObjectReference()
        {
            NetworkCallbacks.OnSpawned -= HandleSpawned;
        }

        public NetworkIdentity GetReferencedNetworkIdentity()
        {
            // Nothing to read
            if (!NetworkID.HasValue) { return null; }

            if (networkBehaviour.netIdentity.isServer)
            {
                if (NetworkServer.spawned.TryGetValue(NetworkID.Value, out NetworkIdentity spawned))
                {
                    return spawned;
                }
            }
            else
            {
                if (NetworkClient.spawned.TryGetValue(NetworkID.Value, out NetworkIdentity spawned))
                {
                    return spawned;
                }
            }

            return null;
        }

        /// <summary>
        /// Sets the reference to a new network identity. Must be called on server.
        /// </summary>
        public virtual void SetReferencedNetworkIdentity(NetworkIdentity referenced)
        {
            if (!InternalNetworkBehavior.isServer)
            {
                Debug.LogError("SetReferencedNetworkIdentity must be called on server!");
                return;
            }

            InternalSetReferencedNetworkIdentity(referenced);
        }

        protected void InternalSetReferencedNetworkIdentity(NetworkIdentity referenced)
        {
            if (referenced == null)
            {
                // Nothing to do
                if (!NetworkID.HasValue)
                {
                    return;
                }

                NetworkID = null;
                OnDirty?.Invoke();

                return;
            }

            // No change
            if (NetworkID == referenced.netId) { return; }

            NetworkID = referenced.netId;

            OnDirty?.Invoke();

            // On server: Notify immediately
            OnSpawned?.Invoke(referenced.gameObject);
        }

        public void Clear()
        {
            if (NetworkID.HasValue)
            {
                NetworkID = null;
                OnCleared?.Invoke();

                OnDirty?.Invoke();
            }
        }

        private void HandleSpawned(uint spawnedNetworkID, GameObject spawnedGameObject)
        {
            if (spawnedNetworkID == NetworkID)
            {
                OnSpawned?.Invoke(spawnedGameObject);
            }
        }

        public override void ClearChanges()
        {

        }

        public override void OnSerializeAll(NetworkWriter writer)
        {
            writer.WriteUIntNullable(NetworkID);
        }

        public override void OnSerializeDelta(NetworkWriter writer)
        {
            writer.WriteUIntNullable(NetworkID);
        }

        public override void OnDeserializeAll(NetworkReader reader)
        {
            HandleDeserialize(reader);
        }

        public override void OnDeserializeDelta(NetworkReader reader)
        {
            HandleDeserialize(reader);
        }

        protected NetworkBehaviour InternalNetworkBehavior
        {
            get => networkBehaviour;
        }

        private void HandleDeserialize(NetworkReader reader)
        {
            bool hadNonNull = NetworkID.HasValue;

            NetworkID = reader.ReadUIntNullable();

            if (!NetworkID.HasValue && hadNonNull)
            {
                OnCleared?.Invoke();
            }

            // Nothing to do; current value is null
            if (!NetworkID.HasValue) { return; }

            // It is possible the object is already spawned at this point, if it is, send the spawned
            // callback as it will not be raised otherwise.
            if (NetworkServer.active)
            {
                if (NetworkServer.spawned.TryGetValue(NetworkID.Value, out NetworkIdentity spawned))
                {
                    OnSpawned?.Invoke(spawned.gameObject);
                }
            }
            else
            {

                if (NetworkClient.spawned.TryGetValue(NetworkID.Value, out NetworkIdentity spawned))
                {
                    OnSpawned?.Invoke(spawned.gameObject);
                }
            }
        }

        public override void QueueHostVisibilityReplay()
        {

        }

        public override void Reset()
        {
            NetworkID = null;
        }

        public override void ResetCallbacks()
        {
            OnSpawned = null;
            OnCleared = null;
        }
    }
}
