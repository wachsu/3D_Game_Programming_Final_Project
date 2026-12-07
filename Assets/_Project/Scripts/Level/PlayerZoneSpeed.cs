using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.Level
{
    internal static class PlayerZoneSpeed
    {
        private static readonly Dictionary<IPlayerMotor, Dictionary<MonoBehaviour, float>> ActiveZones =
            new Dictionary<IPlayerMotor, Dictionary<MonoBehaviour, float>>();

        internal static void Set(IPlayerMotor motor, MonoBehaviour zone, float multiplier)
        {
            if (!ActiveZones.TryGetValue(motor, out var zones))
                ActiveZones.Add(motor, zones = new Dictionary<MonoBehaviour, float>());

            zones[zone] = multiplier;
            Apply(motor, zones);
        }

        internal static void Clear(IPlayerMotor motor, MonoBehaviour zone)
        {
            if (!ActiveZones.TryGetValue(motor, out var zones) || !zones.Remove(zone))
                return;

            if (zones.Count == 0)
                ActiveZones.Remove(motor);

            Apply(motor, zones);
        }

        private static void Apply(IPlayerMotor motor, Dictionary<MonoBehaviour, float> zones)
        {
            if (motor is Object playerObject && playerObject == null)
                return;

            // Slowdown takes precedence where speed zones overlap.
            float multiplier = float.PositiveInfinity;
            foreach (float value in zones.Values)
                multiplier = Mathf.Min(multiplier, value);

            motor.SetSpeedMultiplier(zones.Count == 0 ? 1f : multiplier, 0f);
        }
    }
}

