using System.Collections;
using UnityEngine;

/// <summary>
/// Lightweight procedural combat animation for the imported humanoid knight rig.
/// Bone lookup is tolerant of common Mixamo, Blender and generic humanoid naming.
/// </summary>
public sealed class BattleWarriorAnimator : MonoBehaviour
{
    private Transform[] nodes;
    private Transform hips, spine, chest, head;
    private Transform rightArm, rightForearm, leftArm, leftForearm;
    private Transform leftLeg, leftShin, rightLeg, rightShin;
    private Quaternion hipsRest, spineRest, chestRest, headRest;
    private Quaternion rightArmRest, rightForearmRest, leftArmRest, leftForearmRest;
    private Quaternion leftLegRest, leftShinRest, rightLegRest, rightShinRest;

    private void Awake()
    {
        nodes = GetComponentsInChildren<Transform>(true);
        hips = Find("hips", "pelvis");
        spine = Find("spine", "spine1");
        chest = Find("chest", "spine2", "upperchest");
        head = Find("head");
        rightArm = Find("rightupperarm", "upperarmright", "mixamorigrightarm", "rightarm");
        rightForearm = Find("rightforearm", "lowerarmright", "mixamorigrightforearm", "rightlowerarm");
        leftArm = Find("leftupperarm", "upperarmleft", "mixamorigleftarm", "leftarm");
        leftForearm = Find("leftforearm", "lowerarmleft", "mixamorigleftforearm", "leftlowerarm");
        leftLeg = Find("leftupleg", "thighleft", "mixamorigleftupleg", "leftthigh");
        leftShin = Find("leftleg", "calfleft", "mixamorigleftleg", "leftcalf");
        rightLeg = Find("rightupleg", "thighright", "mixamorigrightupleg", "rightthigh");
        rightShin = Find("rightleg", "calfright", "mixamorigrightleg", "rightcalf");
        hipsRest = Rest(hips); spineRest = Rest(spine); chestRest = Rest(chest); headRest = Rest(head);
        rightArmRest = Rest(rightArm); rightForearmRest = Rest(rightForearm);
        leftArmRest = Rest(leftArm); leftForearmRest = Rest(leftForearm);
        leftLegRest = Rest(leftLeg); leftShinRest = Rest(leftShin);
        rightLegRest = Rest(rightLeg); rightShinRest = Rest(rightShin);
    }

    private Transform Find(params string[] tokens)
    {
        if (nodes == null) return null;
        for (int i = 0; i < nodes.Length; i++)
        {
            string name = nodes[i].name.ToLowerInvariant().Replace("_", "").Replace("-", "").Replace(":", "").Replace(" ", "");
            for (int j = 0; j < tokens.Length; j++)
                if (name.Contains(tokens[j])) return nodes[i];
        }
        return null;
    }

    private static Quaternion Rest(Transform bone) => bone != null ? bone.localRotation : Quaternion.identity;
    private static void Pose(Transform bone, Quaternion rest, Vector3 euler, float weight)
    {
        if (bone != null) bone.localRotation = rest * Quaternion.Euler(euler.x * weight, euler.y * weight, euler.z * weight);
    }

    private void ResetPose()
    {
        if (hips != null) hips.localRotation = hipsRest;
        if (spine != null) spine.localRotation = spineRest;
        if (chest != null) chest.localRotation = chestRest;
        if (head != null) head.localRotation = headRest;
        if (rightArm != null) rightArm.localRotation = rightArmRest;
        if (rightForearm != null) rightForearm.localRotation = rightForearmRest;
        if (leftArm != null) leftArm.localRotation = leftArmRest;
        if (leftForearm != null) leftForearm.localRotation = leftForearmRest;
        if (leftLeg != null) leftLeg.localRotation = leftLegRest;
        if (leftShin != null) leftShin.localRotation = leftShinRest;
        if (rightLeg != null) rightLeg.localRotation = rightLegRest;
        if (rightShin != null) rightShin.localRotation = rightShinRest;
    }

    public IEnumerator PlayAttack(int pieceKind)
    {
        if (pieceKind == 3)
        {
            yield return StartCoroutine(PlaySniperShot());
            yield break;
        }
        Vector3 start = transform.position;
        Vector3 forward = transform.forward;
        float reach = pieceKind == 2 ? .72f : pieceKind == 4 ? .34f : pieceKind == 3 ? .28f : pieceKind == 6 ? .48f : pieceKind == 5 ? .58f : .42f;
        float leapHeight = pieceKind == 2 ? .46f : 0f;

        // Wind-up: the fighter braces, draws the sword arm back and lowers its center of gravity.
        float t = 0f;
        while (t < .20f)
        {
            t += Time.deltaTime;
            float p = Mathf.Clamp01(t / .20f);
            Pose(hips, hipsRest, new Vector3(8f, 0f, 0f), p);
            Pose(spine, spineRest, new Vector3(-12f, 0f, -5f), p);
            Pose(rightArm, rightArmRest, new Vector3(-42f, 0f, -24f), p);
            Pose(rightForearm, rightForearmRest, new Vector3(-48f, 0f, 0f), p);
            Pose(leftArm, leftArmRest, new Vector3(18f, 0f, 18f), p);
            Pose(leftLeg, leftLegRest, new Vector3(18f, 0f, 0f), p);
            Pose(rightLeg, rightLegRest, new Vector3(-12f, 0f, 0f), p);
            transform.position = start - forward * (.08f * p);
            yield return null;
        }

        // First strike: each chess rank gets a distinct silhouette and attack cadence.
        t = 0f;
        float strikeDuration = pieceKind == 4 ? .46f : pieceKind == 5 ? .48f : pieceKind == 2 ? .34f : pieceKind == 3 ? .38f : .28f;
        while (t < strikeDuration)
        {
            t += Time.deltaTime;
            float p = Mathf.Clamp01(t / strikeDuration);
            float swing = Mathf.Sin(p * Mathf.PI);
            float armX = pieceKind == 4 ? -150f : pieceKind == 5 ? -118f : pieceKind == 6 ? -92f : pieceKind == 3 ? -72f : -82f;
            float armZ = pieceKind == 2 ? 18f : pieceKind == 5 ? -34f : -12f;
            Pose(hips, hipsRest, new Vector3(-5f, 22f * swing, 0f), swing);
            Pose(spine, spineRest, new Vector3(18f * swing, 12f * swing, 0f), swing);
            Pose(chest, chestRest, new Vector3(12f * swing, 0f, 0f), swing);
            Pose(rightArm, rightArmRest, new Vector3(armX * p, 0f, armZ * p), p);
            Pose(rightForearm, rightForearmRest, new Vector3(-35f * (1f - p), 0f, 0f), p);
            float offHand = pieceKind == 3 ? 76f : pieceKind == 5 ? 46f : 28f;
            Pose(leftArm, leftArmRest, new Vector3(offHand * swing, 0f, (pieceKind == 3 ? 34f : 22f) * swing), swing);
            Pose(head, headRest, new Vector3(8f * swing, 0f, 0f), swing);
            transform.position = start + forward * (reach * p) + Vector3.up * (leapHeight * Mathf.Sin(p * Mathf.PI));
            yield return null;
        }

        // Follow-through and recovery. Queen and king finish with a second flourish.
        if (pieceKind == 5 || pieceKind == 6)
        {
            t = 0f;
            while (t < .16f)
            {
                t += Time.deltaTime;
                float p = Mathf.Clamp01(t / .16f);
                Pose(rightArm, rightArmRest, new Vector3(-48f, 0f, pieceKind == 5 ? 54f : -42f), p);
                Pose(spine, spineRest, new Vector3(0f, -18f, 0f), p);
                transform.position = start + forward * (reach + .12f * p);
                yield return null;
            }
        }
        t = 0f;
        while (t < .20f)
        {
            t += Time.deltaTime;
            float p = Mathf.Clamp01(t / .20f);
            ResetPose();
            transform.position = Vector3.Lerp(start + forward * reach, start + forward * .05f, p);
            yield return null;
        }
        transform.position = start;
        ResetPose();
    }

    private IEnumerator PlaySniperShot()
    {
        Vector3 home = transform.position;
        Quaternion facing = transform.rotation;
        // The bishop plants both feet, shoulders the rifle and settles behind the optic.
        float t = 0f;
        while (t < .42f)
        {
            t += Time.deltaTime;
            float p = Mathf.Clamp01(t / .42f);
            Pose(hips, hipsRest, new Vector3(5f, 0f, 0f), p);
            Pose(spine, spineRest, new Vector3(-18f, 0f, -4f), p);
            Pose(chest, chestRest, new Vector3(-8f, 0f, 0f), p);
            Pose(head, headRest, new Vector3(18f, 0f, 0f), p);
            Pose(rightArm, rightArmRest, new Vector3(-72f, 0f, -18f), p);
            Pose(rightForearm, rightForearmRest, new Vector3(-82f, 0f, 0f), p);
            Pose(leftArm, leftArmRest, new Vector3(-48f, 0f, 24f), p);
            Pose(leftForearm, leftForearmRest, new Vector3(-34f, 0f, 0f), p);
            Pose(leftLeg, leftLegRest, new Vector3(8f, 0f, 0f), p);
            Pose(rightLeg, rightLegRest, new Vector3(-6f, 0f, 0f), p);
            transform.position = home - transform.forward * (.06f * p);
            yield return null;
        }
        // Tiny breath hold: a sniper steadies the barrel before the shot.
        t = 0f;
        while (t < .28f)
        {
            t += Time.deltaTime;
            float p = Mathf.Clamp01(t / .28f);
            float breath = Mathf.Sin(p * Mathf.PI * 2f) * .8f;
            Pose(chest, chestRest, new Vector3(-8f + breath, 0f, 0f), 1f);
            Pose(head, headRest, new Vector3(18f, 0f, breath * .25f), 1f);
            yield return null;
        }
        // Single sharp trigger pull and shoulder recoil.
        t = 0f;
        while (t < .10f)
        {
            t += Time.deltaTime;
            float p = Mathf.Clamp01(t / .10f);
            Pose(rightArm, rightArmRest, new Vector3(-72f + 9f * p, 0f, -18f), 1f);
            Pose(rightForearm, rightForearmRest, new Vector3(-82f + 12f * p, 0f, 0f), 1f);
            Pose(spine, spineRest, new Vector3(-18f + 12f * p, 0f, -4f), 1f);
            transform.position = home - transform.forward * (.06f + .12f * p);
            yield return null;
        }
        // Hold the sight picture for a beat, then lower the rifle and recover.
        t = 0f;
        while (t < .30f)
        {
            t += Time.deltaTime;
            float p = Mathf.Clamp01(t / .30f);
            Pose(rightArm, rightArmRest, new Vector3(-63f, 0f, -18f), 1f - p * .25f);
            Pose(leftArm, leftArmRest, new Vector3(-42f, 0f, 24f), 1f - p * .25f);
            transform.position = Vector3.Lerp(home - transform.forward * .18f, home, p);
            yield return null;
        }
        ResetPose();
        transform.position = home;
        transform.rotation = facing;
    }

    public IEnumerator PlayDefeat(Vector3 hitDirection)
    {
        Vector3 start = transform.position;
        float t = 0f;
        while (t < .48f)
        {
            t += Time.deltaTime;
            float p = Mathf.Clamp01(t / .48f);
            Pose(hips, hipsRest, new Vector3(-28f * p, 0f, 0f), p);
            Pose(spine, spineRest, new Vector3(48f * p, 0f, 24f * p), p);
            Pose(chest, chestRest, new Vector3(22f * p, 0f, 0f), p);
            Pose(head, headRest, new Vector3(-18f * p, 0f, 0f), p);
            Pose(rightArm, rightArmRest, new Vector3(-62f * p, 0f, 34f * p), p);
            Pose(leftArm, leftArmRest, new Vector3(-54f * p, 0f, -34f * p), p);
            Pose(leftLeg, leftLegRest, new Vector3(42f * p, 0f, 0f), p);
            Pose(rightLeg, rightLegRest, new Vector3(28f * p, 0f, 0f), p);
            transform.position = start + hitDirection * (.32f * p) + Vector3.down * (.10f * p);
            transform.rotation = Quaternion.Euler(0f, 0f, 28f * p);
            yield return null;
        }
    }
}
