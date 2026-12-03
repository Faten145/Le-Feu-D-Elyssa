using System.Collections;
using UnityEngine;

namespace Tunisie.Intro
{
    /// <summary>
    /// PHASE B — La transmission (~0:40 → 1:10).
    /// Élissa rejoint l'enfant et lui remet, un par un : la lanterne (la flamme
    /// passe de main en main), la lanière de taureau (peau roulée), le
    /// papier-indice (ouvert plein écran 3 s, puis rangé dans l'inventaire).
    /// Le joueur prend chaque objet avec le bouton (ou automatiquement après
    /// quelques secondes : impossible de bloquer). Puis « Suis la lumière,
    /// ya weldi. » et Élissa s'efface dans la brume.
    /// </summary>
    public sealed class TransmissionPhase : IntroPhaseRunner
    {
        public override IntroPhase Phase => IntroPhase.Transmission;

        public override IEnumerator Run(IntroContext ctx)
        {
            if (ctx?.Cast == null || ctx.Ui == null)
            {
                Debug.LogWarning("[Intro] TransmissionPhase : contexte incomplet (Cast/UI), phase ignorée.");
                yield break;
            }
            StoryCast cast = ctx.Cast;
            CastSettings cs = cast.Settings;
            UiSettings us = ctx.Settings.ui;
            CameraDirector cam = ctx.CameraDirector;

            // 1) Élissa rejoint l'enfant ; l'enfant se tourne vers elle
            Vector3 child = cast.ChildPosition;
            Vector3 give = cast.GivePosition;
            cast.ElissaAnim.WalkTo(give, cs.elissaWalkSpeed);
            Transform elissa = cast.Elissa.Root;

            // plan à deux, de côté (soleil à gauche : visages en contre-jour, liseré)
            Vector3 mid = (child + give) * 0.5f;
            Vector3 axis = (give - child);
            axis.y = 0f;
            axis = axis.sqrMagnitude > 1e-4f ? axis.normalized : Vector3.forward;
            Vector3 side = Vector3.Cross(Vector3.up, axis);
            if (side.x < 0f) side = -side; // caméra du côté +X (dos au promontoire)
            Vector3 camPos = mid + side * 3.3f + Vector3.up * 1.25f - axis * 0.4f;
            if (cam != null) cam.BlendTo(new StaticShot(camPos, mid + Vector3.up * 1.05f, ctx.Settings.camera.fov - 4f), 3f);

            float timeout = 15f;
            while (cast.ElissaAnim.IsWalking && timeout > 0f)
            {
                timeout -= Time.deltaTime;
                cast.ChildAnim.FaceTowards(elissa.position);
                cast.ChildAnim.LookAt(elissa.position + Vector3.up * 1.55f);
                yield return null;
            }
            cast.ElissaAnim.FaceTowards(child);
            cast.ElissaAnim.LookAt(cast.Child.Head != null ? cast.Child.Head.position : child + Vector3.up);
            cast.ChildAnim.FaceTowards(give);
            yield return new WaitForSeconds(0.6f);

            // 2) la lanterne : bras droit tendu, l'enfant tend la main droite
            cast.ElissaAnim.SetArmPose(false, new Vector3(-70f, 0f, 4f));
            yield return new WaitForSeconds(0.7f);
            cast.ChildAnim.SetArmPose(false, new Vector3(-62f, 0f, 0f));
            yield return WaitForPlayer(ctx, cs.autoTakeDelay);
            cast.Lantern.TransferTo(cast.Child.HandR, 0.7f);
            if (ctx.Audio != null) ctx.Audio.PlayOneShot(ctx.Audio.FlameIgnite, 0.7f);
            ctx.PostFx?.Pulse(0.35f, 0.9f);
            yield return new WaitForSeconds(0.7f);
            ctx.Ui.Inventory.Add(InventoryItem.Lantern);
            cast.ElissaAnim.ClearArmPose(false);
            cast.ChildAnim.SetArmPose(false, StoryCast.ChildLanternPose);
            yield return new WaitForSeconds(0.8f);

            // 3) la lanière de taureau (peau roulée) : main gauche
            cast.ElissaAnim.SetArmPose(true, new Vector3(-68f, 0f, -4f));
            yield return new WaitForSeconds(0.7f);
            cast.ChildAnim.SetArmPose(true, new Vector3(-60f, 0f, 0f));
            yield return WaitForPlayer(ctx, cs.autoTakeDelay);
            cast.Hide.TransferTo(cast.Child.HandL, StoryCast.HideInHandOffset, StoryCast.HideInHandEuler, 0.6f);
            yield return new WaitForSeconds(0.6f);
            ctx.Ui.Inventory.Add(InventoryItem.Hide);
            cast.ElissaAnim.ClearArmPose(true);
            cast.ChildAnim.SetArmPose(true, new Vector3(-25f, 0f, -6f));
            yield return new WaitForSeconds(0.7f);

            // 4) le papier-indice : elle le prend à sa ceinture et le tend
            cast.Paper.TransferTo(cast.Elissa.HandR, StoryCast.PaperInHandOffset, Vector3.zero, 0.5f);
            yield return new WaitForSeconds(0.5f);
            cast.ElissaAnim.SetArmPose(false, new Vector3(-72f, 0f, 2f));
            yield return new WaitForSeconds(0.6f);
            yield return WaitForPlayer(ctx, cs.autoTakeDelay);
            cast.Paper.TransferTo(cast.Child.HandR, StoryCast.PaperInHandOffset, Vector3.zero, 0.4f);
            yield return new WaitForSeconds(0.45f);
            cast.Paper.gameObject.SetActive(false);
            ctx.Ui.PaperHint.Play(us.paperFullscreenSeconds, ctx.Ui.Inventory.GetSlot(InventoryItem.Paper));
            while (ctx.Ui.PaperHint.IsBusy) yield return null;
            ctx.Ui.Inventory.Add(InventoryItem.Paper);
            cast.ElissaAnim.ClearArmPose(false);
            IntroEvents.RaiseItemsGiven();

            // 5) la phrase
            yield return new WaitForSeconds(0.5f);
            ctx.Ui.Subtitles.ShowLine(us.lineFr, us.lineEn, us.lineAr, us.subtitleDuration);
            yield return new WaitForSeconds(us.subtitleDuration + 0.4f);

            // 6) elle s'éloigne vers la mer et s'efface dans la brume
            cast.ElissaAnim.LookAt(null);
            Vector3 away = give + axis * 5f;
            cast.ElissaAnim.WalkTo(away, cs.elissaWalkSpeed * 0.8f);
            yield return new WaitForSeconds(1.2f);
            cast.ElissaAnim.FadeTo(0f, 2.8f);
            cast.ChildAnim.LookAt(elissa.position + Vector3.up * 1.5f);
            float t = 0f;
            while (t < 3.2f)
            {
                t += Time.deltaTime;
                if (elissa.gameObject.activeInHierarchy) cast.ChildAnim.LookAt(elissa.position + Vector3.up * 1.5f);
                yield return null;
            }
            cast.ElissaAnim.StopWalking();
            cast.ChildAnim.LookAt(null);
            yield return new WaitForSeconds(0.8f);
        }

        /// <summary>Invite (anneau) + attente du bouton, ou prise automatique après 'delay'.</summary>
        private static IEnumerator WaitForPlayer(IntroContext ctx, float delay)
        {
            // NB : itérateur imbriqué volontairement simple (null uniquement)
            ctx.Ui.Prompt.Show(true);
            float t = 0f;
            while (t < delay && !InputBridge.ActionDown)
            {
                t += Time.deltaTime;
                yield return null;
            }
            ctx.Ui.Prompt.Show(false);
        }

        public override void Abort(IntroContext ctx)
        {
            if (ctx?.Ui != null)
            {
                ctx.Ui.Prompt.Show(false);
            }
        }

        public override void ResetState(IntroContext ctx)
        {
            if (ctx?.Ui != null)
            {
                ctx.Ui.Inventory.Clear();
                ctx.Ui.PaperHint.HideImmediate();
                ctx.Ui.Subtitles.HideImmediate();
                ctx.Ui.Prompt.Show(false);
            }
            ctx?.Cast?.SetElissaLanded();
            ctx?.Cast?.PlaceChildWaiting();
        }

        public override void ApplyEndState(IntroContext ctx)
        {
            if (ctx?.Ui != null)
            {
                ctx.Ui.Inventory.AddImmediate(InventoryItem.Lantern);
                ctx.Ui.Inventory.AddImmediate(InventoryItem.Hide);
                ctx.Ui.Inventory.AddImmediate(InventoryItem.Paper);
                ctx.Ui.PaperHint.HideImmediate();
                ctx.Ui.Subtitles.HideImmediate();
            }
            ctx?.Cast?.SetItemsWithChild();
        }
    }
}
