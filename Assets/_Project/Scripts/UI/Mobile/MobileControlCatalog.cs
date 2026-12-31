using System;
using System.Collections.Generic;
using UnityEngine;

namespace FlagBandits.UI
{
    /// <summary>
    /// Where one control sits, in reference px inside the padded SafeArea. x is the distance from the
    /// control's centre to its side edge and y the distance to the bottom edge, so the control stays
    /// under the same thumb on every aspect ratio.
    /// </summary>
    [Serializable]
    public struct MobileControlPlacement
    {
        public const int Left = 0;
        public const int Right = 1;

        public string id;
        public int side;
        public float x;
        public float y;
        public float scale;

        public MobileControlPlacement(string id, int side, float x, float y, float scale = 1f)
        {
            this.id = id;
            this.side = side;
            this.x = x;
            this.y = y;
            this.scale = scale;
        }

        public bool Approximately(MobileControlPlacement other)
        {
            return side == other.side
                && Mathf.Abs(x - other.x) < 0.5f
                && Mathf.Abs(y - other.y) < 0.5f
                && Mathf.Abs(scale - other.scale) < 0.005f;
        }
    }

    /// <summary>Static description of one editable touch control.</summary>
    public sealed class MobileControlSpec
    {
        public readonly string Id;
        public readonly string DisplayName;
        public readonly Vector2 Size;
        public readonly bool IsRound;
        public readonly MobileControlPlacement Default;

        /// <summary>Highest point the control may reach, as a fraction of the SafeArea height.</summary>
        public readonly float MaxTopFraction;

        public MobileControlSpec(string id, string displayName, Vector2 size, bool isRound, int side, float x, float y, float maxTopFraction = 1f)
        {
            Id = id;
            DisplayName = displayName;
            Size = size;
            IsRound = isRound;
            Default = new MobileControlPlacement(id, side, x, y);
            MaxTopFraction = maxTopFraction;
        }
    }

    /// <summary>
    /// The single source for control ids, names, default positions and sizes, used by the live HUD,
    /// the main menu preview and the layout editor. Sizes match GameHUD.prefab at 1920x1080; positions
    /// follow UI_DESIGN.md 7.2 and override the prefab.
    /// </summary>
    public static class MobileControlCatalog
    {
        public const string Fire = "fire";
        public const string Jump = "jump";
        public const string Reload = "reload"; // the SWAP button; the id is kept for the prefab field
        public const string Grenade = "grenade";
        public const string Context = "context";
        public const string Joystick = "joystick";

        // The move zone covers the bottom 85% of the SafeArea. The stick must stay inside it to work.
        private const float MoveZoneTop = 0.85f;

        public static readonly IReadOnlyList<MobileControlSpec> All = new[]
        {
            new MobileControlSpec(Fire, "FIRE / AIM", new Vector2(180f, 180f), true, MobileControlPlacement.Right, 180f, 170f),
            new MobileControlSpec(Jump, "JUMP", new Vector2(132f, 132f), true, MobileControlPlacement.Right, 385f, 100f),
            new MobileControlSpec(Reload, "SWAP", new Vector2(124f, 124f), true, MobileControlPlacement.Right, 170f, 368f),
            new MobileControlSpec(Grenade, "GRENADE", new Vector2(124f, 124f), true, MobileControlPlacement.Right, 365f, 300f),
            new MobileControlSpec(Context, "ACTION", new Vector2(260f, 120f), false, MobileControlPlacement.Right, 590f, 340f),
            new MobileControlSpec(Joystick, "MOVE STICK", new Vector2(210f, 210f), true, MobileControlPlacement.Left, 260f, 250f, MoveZoneTop)
        };

        public static MobileControlSpec Find(string id)
        {
            for (int i = 0; i < All.Count; i++)
            {
                if (All[i].Id == id) return All[i];
            }
            return null;
        }
    }
}
