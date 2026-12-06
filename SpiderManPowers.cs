using System;
using System.Drawing;
using System.Windows.Forms;
using GTA;
using GTA.Math;

// Spider-Man powers for GTA V (single player only).
// Requires ScriptHookV + ScriptHookVDotNet v3 (3.4 or newer, uses IntersectFlags).
// Controls:
//   F7        - toggle powers on/off
//   Hold E    - shoot a web at what you're looking at and swing/pull toward it
//   (always)  - super jump, and a soft landing so you don't die from falls
public class SpiderManPowers : Script
{
    bool enabled = true;
    bool swinging;
    Vector3 anchor;

    const float MaxRange = 70f;   // how far a web can reach (meters)
    const float MaxSpeed = 40f;   // top speed while swinging
    const float Pull = 55f;       // pull strength toward the anchor
    const float MaxFallSpeed = -14f;

    public SpiderManPowers()
    {
        Tick += OnTick;
        KeyDown += OnKeyDown;
        KeyUp += OnKeyUp;
        Interval = 0;
    }

    void OnKeyDown(object sender, KeyEventArgs e)
    {
        if (e.KeyCode == Keys.F7)
        {
            enabled = !enabled;
            swinging = false;
            GTA.UI.Screen.ShowSubtitle("Spider powers " + (enabled ? "ON" : "OFF"));
            return;
        }

        if (enabled && e.KeyCode == Keys.E && !swinging)
            TryAttachWeb();
    }

    void OnKeyUp(object sender, KeyEventArgs e)
    {
        if (e.KeyCode == Keys.E)
            swinging = false;
    }

    void TryAttachWeb()
    {
        Ped ped = Game.Player.Character;
        if (ped == null || !ped.Exists() || ped.IsInVehicle())
            return;

        Vector3 origin = ped.Position + new Vector3(0f, 0f, 1f);
        // aim where the camera looks, tilted upward a bit so you can swing from buildings
        Vector3 dir = (GameplayCamera.ForwardVector + new Vector3(0f, 0f, 0.6f)).Normalized;

        RaycastResult hit = World.Raycast(
            origin,
            origin + dir * MaxRange,
            IntersectFlags.Map | IntersectFlags.Objects,
            ped);

        if (hit.DidHit)
        {
            anchor = hit.HitPosition;
            swinging = true;
        }
    }

    void OnTick(object sender, EventArgs e)
    {
        if (!enabled)
            return;

        Player player = Game.Player;
        Ped ped = player.Character;
        if (ped == null || !ped.Exists() || ped.IsDead)
        {
            swinging = false;
            return;
        }

        // Super jump
        player.SetSuperJumpThisFrame();

        // Soft landing: cap the falling speed so falls don't kill you
        if (ped.IsFalling || ped.IsInAir)
        {
            Vector3 v = ped.Velocity;
            if (v.Z < MaxFallSpeed)
                ped.Velocity = new Vector3(v.X, v.Y, MaxFallSpeed);
        }

        // Web swing
        if (swinging)
        {
            Vector3 toAnchor = anchor - ped.Position;
            if (toAnchor.Length() < 4f)
            {
                swinging = false;
                return;
            }

            ped.CanRagdoll = false;

            Vector3 vel = ped.Velocity + toAnchor.Normalized * (Pull * Game.LastFrameTime);
            if (vel.Length() > MaxSpeed)
                vel = vel.Normalized * MaxSpeed;
            ped.Velocity = vel;

            World.DrawLine(ped.Bones[Bone.SkelRightHand].Position, anchor, Color.White);
        }
        else
        {
            ped.CanRagdoll = true;
        }
    }
}
