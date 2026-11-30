using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using static SpiderKingRig;

/// <summary>The crescents and shots in flight, their waves, paths, and
/// hits.</summary>
public sealed class SpiderKingShots {
    // private members  ########################################################
    private readonly SpiderKingRig rig;
    private readonly SpiderKingConfig config;

    public SpiderKingShots(SpiderKingRig rig) {
        this.rig = rig;
        config = rig.config;
    }

    // Public Methods  #########################################################
    // a crescent bulging forward, as wide as slashWidthU, flat on the bark
    public void LaunchCrescent(float directionDeg) {
        SpiderKingCrescent crescent = new SpiderKingCrescent {
            originAngle = rig.spiderAngle,
            originY = rig.spiderY,
            directionDeg = directionDeg,
            distanceU = 0.8f,
            parts = new Transform[CRESCENT_STRANDS * CRESCENT_PARTS
                + CRESCENT_SPOKES],
        }
        ;
        for (int i = 0; i < crescent.parts.Length; i++) {
            crescent.parts[i] =
                rig.Feedback.CreatePrimitive(PrimitiveType.Cylinder,
                "SilkBlade", Vector3.one * 0.1f, config.SilkColor).transform;
        }
        rig.crescents.Add(crescent);
        rig.Parry.Burst(rig.body.HeadPosition, config.SilkColor, 6);
    }

    public void UpdateCrescents() {
        for (int i = rig.crescents.Count - 1; i >= 0; i--) {
            SpiderKingCrescent crescent = rig.crescents[i];
            float speedU = config.SlashSpeedU * rig.SpeedScale;
            if (crescent.isReflected) {
                // the clash: it slows into the tail, sparks, holds, then
                // speeds off back to where it was slashed from, the spider
                crescent.clashS += Time.unscaledDeltaTime;
                float inShare = SpiderKingParry.ClashIn(crescent.clashS);
                if (inShare < 1f) {
                    crescent.distanceU = Mathf.Lerp(crescent.parryDistanceU,
                        crescent.contactDistanceU, inShare * inShare);
                } else {
                    if (!crescent.hasClashed) {
                        crescent.hasClashed = true;
                        rig.Parry.Clash(rig.Parry.CrescentContact(crescent));
                    }
                    float outShare = SpiderKingParry.ClashOut(crescent.clashS);
                    float kick = 1f - (1f - outShare) * (1f - outShare);
                    crescent.distanceU = Mathf.Lerp(crescent.contactDistanceU,
                        0.8f, kick);
                    if (outShare >= 1f) {
                        RemoveCrescent(crescent);
                        rig.Parry.Burst(rig.body.HeadPosition,
                            config.GoldenColor, 14);
                        rig.Damage.Hurt(config.SlashParryDamage);
                        if (rig.phase != SpiderKingPhase.Fighting) {
                            break;
                        }
                        continue;
                    }
                }
                rig.Parry.ClashTrail(crescent.clashS,
                    CrescentPoint(crescent, 0f),
                    ref crescent.nextFxS);
                ClearPath(ref crescent.path);
                DrawCrescent(crescent, true);
                continue;
            }
            float lastDistanceU = crescent.distanceU;
            crescent.distanceU += speedU * Time.deltaTime;
            if (crescent.distanceU > config.SlashRangeU + 4f) {
                RemoveCrescent(crescent);
                continue;
            }
            // to the monkey's near edge, the side the slash comes from
            float ahead = CrescentAhead(crescent, out float across)
                - MONKEY_EDGE_U;
            bool isOnWay =
                Mathf.Abs(across) <= rig.SlashWidthNowU * 0.5f + 0.6f;
            bool isGold = isOnWay && ahead >= -0.5f
                && ahead <= rig.WaveGoldNowU;
            DrawCrescent(crescent, isGold);
            DrawCrescentPath(crescent);
            if (isOnWay && ahead >= -0.5f && ahead <= rig.ParryReachNowU
                && rig.Parry.IsParryArmed()) {
                rig.Parry.OnCrescentParried(crescent);
                continue;
            }
            if (isGold && !rig.hasTaughtSlash && !rig.isTeachFrozen) {
                rig.Parry.FreeForLesson();
                rig.isTeachFrozen = true;
                rig.frozenCrescent = crescent;
                rig.lastTapTime = -10f;
                rig.Teaching.ShowLessonToast(PopUpId.BossParryNow);
            }
            if (IsHitByCrescent(crescent, lastDistanceU)
                && Time.time >= rig.saveGraceEndTime) {
                RemoveCrescent(crescent);
                // a loss or the armor clears the list, so stop here
                rig.Damage.LethalHit("Hit!");
                break;
            }
        }
    }

    // how far the monkey is ahead of the crescent's middle along its way,
    // & how far across it
    public float CrescentAhead(SpiderKingCrescent crescent, out float across) {
        Vector3 at = rig.monkey.position;
        float mu = Mathf.DeltaAngle(crescent.originAngle, rig.AngleOf(at))
            * Mathf.Deg2Rad * config.TrunkRadiusU;
        float mv = at.y - crescent.originY;
        float radians = crescent.directionDeg * Mathf.Deg2Rad;
        float along = mu * Mathf.Cos(radians) + mv * Mathf.Sin(radians);
        across = -mu * Mathf.Sin(radians) + mv * Mathf.Cos(radians);
        return along - (crescent.distanceU + CRESCENT_BULGE_U);
    }

    // a point of the crescent: lateral from -1 to 1 across it, back that
    // far behind its front
    public Vector3 CrescentPoint(SpiderKingCrescent crescent, float lateral,
        float back = 0f) {
        float radians = crescent.directionDeg * Mathf.Deg2Rad;
        float du = Mathf.Cos(radians);
        float dv = Mathf.Sin(radians);
        float side = lateral * rig.SlashWidthNowU * 0.5f;
        float ahead = crescent.distanceU - back
            + CRESCENT_BULGE_U * (1f - lateral * lateral);
        return rig.Attacks.BarkPoint(crescent.originAngle, crescent.originY,
            du * ahead - dv * side, dv * ahead + du * side);
    }

    // a silk blade: three silk strands one behind the other, tied by short
    // spokes like a torn piece of web; thick & pinkish purple, reddening as
    // it nears, flashing red when it can be batted back, gold flying back;
    // only its look, its width & hit are as before
    public void DrawCrescent(SpiderKingCrescent crescent, bool isGold) {
        float near = Mathf.Clamp01(crescent.distanceU
            / Mathf.Max(0.1f, config.SlashRangeU));
        Color color = crescent.isReflected
            ? config.GoldenColor
            : ShotTint(near, isGold);
        int index = 0;
        for (int strand = 0; strand < CRESCENT_STRANDS; strand++) {
            float back = strand * 0.3f;
            float width = 1f - strand * 0.15f;
            for (int i = 0; i < CRESCENT_PARTS; i++) {
                float l0 = (-1f + 2f * i / CRESCENT_PARTS) * width;
                float l1 = (-1f + 2f * (i + 1) / CRESCENT_PARTS) * width;
                float middle = 1f - Mathf.Abs((l0 + l1) * 0.5f);
                SetCrescentPart(crescent, index++,
                    CrescentPoint(crescent, l0, back),
                    CrescentPoint(crescent, l1, back),
                    Mathf.Lerp(CRESCENT_TIP_THICK_U, strand == 0
                        ? CRESCENT_FRONT_THICK_U : CRESCENT_BACK_THICK_U,
                        middle),
                    color);
            }
        }
        for (int i = 0; i < CRESCENT_SPOKES; i++) {
            float lateral = -0.8f + 1.6f * i / (CRESCENT_SPOKES - 1f);
            SetCrescentPart(crescent, index++,
                CrescentPoint(crescent, lateral, 0f),
                CrescentPoint(crescent, lateral * 0.7f,
                    (CRESCENT_STRANDS - 1) * 0.3f),
                CRESCENT_SPOKE_THICK_U, color);
        }
    }

    // a blade's look: its strands' thickness at the tips, in the front
    // strand's middle & the back ones', its spokes'; u
    private const float CRESCENT_TIP_THICK_U = 0.12f;
    private const float CRESCENT_FRONT_THICK_U = 0.42f;
    private const float CRESCENT_BACK_THICK_U = 0.24f;
    private const float CRESCENT_SPOKE_THICK_U = 0.1f;
    // share of white the red of a shot in its parry window flashes to
    private const float PARRY_FLASH_WHITE = 0.5f;

    // a shot's tint: pinkish purple far, red near, flashing red in its parry
    // window
    private Color ShotTint(float near, bool isParryWindow) {
        if (isParryWindow) {
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 30f);
            return Color.Lerp(config.WarnColor, Color.white,
                pulse * PARRY_FLASH_WHITE);
        }
        return Color.Lerp(config.ShotColor, config.WarnColor, near);
    }

    public void SetCrescentPart(SpiderKingCrescent crescent, int index,
        Vector3 from,
        Vector3 to, float thickness, Color color) {
        SpiderKingFeedback.SetLine(crescent.parts[index], from, to, thickness);
        rig.Feedback.SetColor(crescent.parts[index].GetComponent<Renderer>(),
            color);
    }

    // the monkey where the crescent is now, along it & across it
    // the monkey swept over by the crescent's front this step, from where it
    // was to where it is, so a fast one never skips past
    public bool IsHitByCrescent(SpiderKingCrescent crescent,
        float lastDistanceU) {
        Vector3 at = rig.monkey.position;
        float mu = Mathf.DeltaAngle(crescent.originAngle, rig.AngleOf(at))
            * Mathf.Deg2Rad * config.TrunkRadiusU;
        float mv = at.y - crescent.originY;
        float radians = crescent.directionDeg * Mathf.Deg2Rad;
        float along = mu * Mathf.Cos(radians) + mv * Mathf.Sin(radians);
        float across = -mu * Mathf.Sin(radians) + mv * Mathf.Cos(radians);
        float halfWidth = rig.SlashWidthNowU * 0.5f;
        if (Mathf.Abs(across) > halfWidth) {
            return false;
        }
        float lateral = across / halfWidth;
        float bulge = CRESCENT_BULGE_U * (1f - lateral * lateral);
        float back = lastDistanceU + bulge - 0.8f;
        float front = crescent.distanceU + bulge + 0.8f;
        return along >= back && along <= front;
    }

    public void RemoveCrescent(SpiderKingCrescent crescent) {
        // one let through breaks the row of parries
        if (!crescent.isReflected) {
            rig.slashParryRow = 0;
        }
        ClearPath(ref crescent.path);
        foreach (Transform part in crescent.parts) {
            if (part != null) {
                UnityEngine.Object.Destroy(part.gameObject);
            }
        }
        rig.crescents.Remove(crescent);
    }

    // Danger Path  ------------------------------------------------------------
    // a thin line that shows where a web shot or a slash will go: dim when
    // far, red & pulsing when near; it shrinks behind the shot as it flies
    public void DrawShotPath(SpiderKingShot shot) {
        if (shot.path == null) {
            shot.path = BuildPath("WebPath");
        }
        float start = shot.isCharging ? 0f : shot.t;
        float urgency = shot.isCharging ? shot.fill : shot.t;
        Vector3 last = PathPoint(shot, start);
        for (int i = 0; i < PATH_PARTS; i++) {
            Vector3 next = PathPoint(shot,
                Mathf.Lerp(start, 1f, (i + 1f) / PATH_PARTS));
            SetPathPart(shot.path[i], last, next, urgency);
            last = next;
        }
    }

    // where the "Web!" sign rides: the middle of the shot's path
    public Vector3 SignPoint(SpiderKingShot shot) {
        float start = shot.isCharging ? 0f : shot.t;
        return PathPoint(shot, Mathf.Lerp(start, 1f, 0.5f));
    }

    // the slash's path: straight along its way from the blade's front to the
    // end of its range
    public void DrawCrescentPath(SpiderKingCrescent crescent) {
        if (crescent.path == null) {
            crescent.path = BuildPath("SlashPath");
        }
        float range = Mathf.Max(0.1f, config.SlashRangeU);
        float urgency = Mathf.Clamp01(crescent.distanceU / range);
        float radians = crescent.directionDeg * Mathf.Deg2Rad;
        float du = Mathf.Cos(radians);
        float dv = Mathf.Sin(radians);
        float first = Mathf.Min(crescent.distanceU, range);
        for (int i = 0; i < PATH_PARTS; i++) {
            float d0 = Mathf.Lerp(first, range, i / (float)PATH_PARTS);
            float d1 = Mathf.Lerp(first, range, (i + 1f) / PATH_PARTS);
            SetPathPart(crescent.path[i],
                rig.Attacks.BarkPoint(crescent.originAngle, crescent.originY,
                    du * d0, dv * d0),
                rig.Attacks.BarkPoint(crescent.originAngle, crescent.originY,
                    du * d1, dv * d1),
                urgency);
        }
    }

    private Transform[] BuildPath(string objectName) {
        Transform[] path = new Transform[PATH_PARTS];
        for (int i = 0; i < path.Length; i++) {
            path[i] = rig.Feedback.CreateIndicator(PrimitiveType.Cylinder,
                objectName, Vector3.one * 0.1f, config.WarnColor,
                config.ArrowThinMaterial, DangerIndicatorPlane.Line,
                1f).transform;
        }
        return path;
    }

    private void SetPathPart(Transform part, Vector3 from, Vector3 to,
        float urgency) {
        SpiderKingFeedback.SetLine(part, from, to, config.DangerPathWidthU);
        Renderer renderer = part.GetComponent<Renderer>();
        rig.Feedback.SetIndicatorColor(renderer,
            Color.Lerp(config.WarnColor * 0.5f, config.WarnColor, urgency));
        rig.Feedback.SetIndicatorUrgency(renderer, urgency);
    }

    private static void ClearPath(ref Transform[] path) {
        if (path == null) {
            return;
        }
        foreach (Transform part in path) {
            if (part != null) {
                UnityEngine.Object.Destroy(part.gameObject);
            }
        }
        path = null;
    }

    // Shots  ------------------------------------------------------------------
    public SpiderKingShot NewShot(SpiderKingShotKind kind, Vector3 target) {
        SpiderKingShot shot = new SpiderKingShot {
            kind = kind,
            target = target,
            from = rig.body.HeadPosition,
            isCharging = true,
        }
        ;
        // the ball is the charge orb at the head
        shot.ball =
            rig.Feedback.CreatePrimitive(PrimitiveType.Sphere, kind.ToString(),
            Vector3.one * 0.4f, config.SilkColor).transform;
        shot.wave = BuildWave();
        shot.wave.gameObject.SetActive(false);
        shot.length = PathLength(shot);
        rig.shots.Add(shot);
        return shot;
    }

    // a silk bullet: one long glowing capsule, flying along its length
    public Transform BuildWave() {
        Transform bullet = new GameObject("SilkBullet").transform;
        bullet.SetParent(rig.host, false);
        Transform core =
            rig.Feedback.CreatePrimitive(PrimitiveType.Capsule, "Bullet",
            Vector3.one, Color.white).transform;
        core.SetParent(bullet, false);
        core.localRotation = Quaternion.Euler(90f, 0f, 0f);
        core.localScale = new Vector3(0.45f, 0.75f, 0.45f);
        return bullet;
    }

    public void ColorWave(Transform wave, Color color) {
        foreach (Renderer part in
            wave.GetComponentsInChildren<Renderer>(true)) {
            rig.Feedback.SetColor(part, color);
        }
    }

    public void RemoveShot(SpiderKingShot shot) {
        ClearPath(ref shot.path);
        if (shot.ball != null) {
            UnityEngine.Object.Destroy(shot.ball.gameObject);
        }
        if (shot.wave != null) {
            UnityEngine.Object.Destroy(shot.wave.gameObject);
        }
        if (shot.web != null) {
            UnityEngine.Object.Destroy(shot.web.gameObject);
        }
        rig.shots.Remove(shot);
    }

    public void ClearShots() {
        while (rig.shots.Count > 0) {
            RemoveShot(rig.shots[0]);
        }
        rig.chargingShot = null;
    }

    // bullets home in on the monkey; a batted back one flies back from
    // where it was hit
    public Vector3 PathPoint(SpiderKingShot shot, float t) {
        Vector3 to = shot.isReflected ? shot.target : rig.monkey.position;
        return rig.Movement.ArcPoint(shot.from, to, t, 1.5f);
    }

    public float PathLength(SpiderKingShot shot) {
        float length = 0f;
        Vector3 last = PathPoint(shot, 0f);
        for (int i = 1; i <= PATH_PARTS; i++) {
            Vector3 next = PathPoint(shot, i / (float)PATH_PARTS);
            length += Vector3.Distance(last, next);
            last = next;
        }
        return Mathf.Max(0.1f, length);
    }

    public void UpdateShots() {
        for (int i = rig.shots.Count - 1; i >= 0; i--) {
            SpiderKingShot shot = rig.shots[i];
            if (shot.ball == null) {
                rig.shots.RemoveAt(i);
                continue;
            }
            if (shot.isCharging) {
                shot.from = rig.body.HeadPosition;
                shot.length = PathLength(shot);
                // the orb swells & throbs at the head
                float throb = 1f + 0.15f * Mathf.Sin(Time.time * 40f);
                shot.ball.position = rig.body.HeadPosition;
                shot.ball.localScale = Vector3.one
                    * (0.2f + 0.9f * shot.fill) * throb;
                DrawShotPath(shot);
                continue;
            }
            if (shot.isReflected) {
                ClearPath(ref shot.path);
                HideWebMorph(shot);
                UpdateClashShot(shot);
                continue;
            }
            shot.length = PathLength(shot);
            float speedU = config.WebShotSpeedU * rig.SpeedScale;
            shot.t += speedU * Time.deltaTime / shot.length;
            shot.t = Mathf.Clamp01(shot.t);
            Vector3 at = PathPoint(shot, shot.t);
            shot.lastPosition = at;
            shot.ball.gameObject.SetActive(false);
            // to the monkey's near edge, the side the bullet comes from
            float toMonkey = Vector3.Distance(at, rig.monkey.position)
                - MONKEY_EDGE_U;
            bool isGold = toMonkey <= rig.WaveGoldNowU;
            DrawWave(shot, at, isGold);
            DrawShotPath(shot);
            if (toMonkey <= rig.ParryReachNowU && rig.Parry.IsParryArmed()) {
                rig.Parry.OnParry(shot, at);
                continue;
            }
            if (isGold && !rig.hasTaughtWeb && !rig.isTeachFrozen) {
                rig.Parry.FreezeForParry(shot);
            }
            if (shot.t >= 1f) {
                RemoveShot(shot);
                Vector3 landing = rig.monkey.position;
                rig.Arena.PlaceWeb(rig.AngleOf(landing), landing.y);
                // the shot web lands on an invincible monkey: it holds not
                if (MonkeyHearts.IsInvulnerable) {
                    Achievements.NoteInvincibleDodge();
                }
            }
        }
    }

    // the batted back bullet: slows into the tail, sparks, holds, then
    // speeds off back to the spider, sticking & hurting it
    public void UpdateClashShot(SpiderKingShot shot) {
        shot.clashS += Time.unscaledDeltaTime;
        Vector3 contact = rig.Parry.EdgeToward(shot.clashFrom);
        Vector3 at;
        float inShare = SpiderKingParry.ClashIn(shot.clashS);
        if (inShare < 1f) {
            at = Vector3.Lerp(shot.clashFrom, contact, inShare * inShare);
        } else {
            if (!shot.hasClashed) {
                shot.hasClashed = true;
                rig.Parry.Clash(contact);
            }
            float outShare = SpiderKingParry.ClashOut(shot.clashS);
            float kick = 1f - (1f - outShare) * (1f - outShare);
            at = outShare <= 0f
                ? contact + Random.insideUnitSphere * 0.12f
                : rig.Movement.ArcPoint(contact, rig.body.HeadPosition, kick,
                    1.5f);
            if (outShare >= 1f) {
                RemoveShot(shot);
                rig.Parry.Burst(rig.body.HeadPosition, config.GoldenColor, 14);
                rig.Parry.WebTheSpider();
                rig.Damage.Hurt(config.WebParryDamage);
                return;
            }
        }
        rig.Parry.ClashTrail(shot.clashS, at, ref shot.nextFxS);
        Vector3 heading = at - shot.lastPosition;
        shot.lastPosition = at;
        shot.wave.gameObject.SetActive(true);
        if (heading.sqrMagnitude > 0.000001f) {
            shot.wave.SetPositionAndRotation(at,
                Quaternion.LookRotation(heading.normalized, Vector3.up));
        } else {
            shot.wave.position = at;
        }
        shot.wave.localScale = Vector3.one * 1.2f;
        ColorWave(shot.wave, config.GoldenColor);
    }

    // the bullet flies along its length; pinkish purple, reddening as it
    // nears, flashing red once close
    // enough to parry
    public void DrawWave(SpiderKingShot shot, Vector3 at, bool isGold) {
        shot.wave.gameObject.SetActive(true);
        float step = shot.isReflected ? -0.05f : 0.05f;
        Vector3 ahead = PathPoint(shot, Mathf.Clamp01(shot.t + step));
        Vector3 heading = ahead - at;
        if (heading.sqrMagnitude < 0.0001f) {
            heading = rig.monkey.position - at;
        }
        if (heading.sqrMagnitude > 0.0001f) {
            shot.wave.SetPositionAndRotation(at,
                Quaternion.LookRotation(heading.normalized, Vector3.up));
        } else {
            shot.wave.position = at;
        }
        Color color = shot.isReflected
            ? config.GoldenColor
            : ShotTint(shot.t, isGold);
        float morph = WebMorphShare(shot.t);
        shot.wave.localScale = Vector3.one * (isGold ? 1.25f : 1f)
            * Mathf.Lerp(1f, config.WebMorphBulletEndScale, morph);
        ColorWave(shot.wave, color);
        DrawWebMorph(shot, at, morph);
    }

    // how far the bullet has turned into the web, 0 plain ~ 1 landed
    public float WebMorphShare(float t) {
        float start = config.WebMorphStartShare;
        return Mathf.Clamp01((t - start) / Mathf.Max(0.01f, 1f - start));
    }

    // the web swells on the bullet & slides to the trunk spot it lands on,
    // face outward as the laid one, so the landing only hands it over
    public void DrawWebMorph(SpiderKingShot shot, Vector3 at, float morph) {
        if (morph <= 0f) {
            HideWebMorph(shot);
            return;
        }
        if (shot.web == null) {
            shot.web = rig.Arena.BuildWebDecor(out shot.webRestScale);
        }
        Vector3 landing = rig.monkey.position;
        float angle = rig.AngleOf(landing);
        Vector3 onTrunk = rig.PointOnTrunk(angle, landing.y,
            config.TrunkRadiusU + 0.02f);
        shot.web.gameObject.SetActive(true);
        shot.web.SetPositionAndRotation(Vector3.Lerp(at, onTrunk, morph),
            Quaternion.Euler(0f, -angle, 0f));
        shot.web.localScale = shot.webRestScale
            * (config.WebMorphEndScale * morph);
    }

    public void HideWebMorph(SpiderKingShot shot) {
        if (shot.web != null) {
            shot.web.gameObject.SetActive(false);
        }
    }

}
