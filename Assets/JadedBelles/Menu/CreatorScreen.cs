using System;
using CharacterCreation;
using UnityEngine;

namespace GameMenus
{
    /// <summary>The character builder screen: choices on the left, the model turning on the right.</summary>
    public sealed class CreatorScreen : MonoBehaviour
    {
        const float TurnSpeed = 60f;
        CharacterCatalog catalog;
        CharacterBuilder builder;
        AudioSource voice;
        Transform stand;
        GameObject model;
        float turn = 180f;

        public void Show(MenuUi ui, CharacterCatalog from, Transform at, Action<CharacterProfile> done, Action back)
        {
            catalog = from;
            stand = at;
            builder = new CharacterBuilder(catalog.Options());
            if (voice == null)
            {
                voice = gameObject.AddComponent<AudioSource>();
                voice.playOnAwake = false;
                Settings.AudioChannel.Tag(voice, Settings.Channel.Voice);
            }

            ui.Clear();
            var p = ui.Panel(new Vector2(0.04f, 0.5f), 720, "Create your character");
            ui.Label(p, "Name");
            ui.Input(p, builder.Profile.name, CharacterBuilder.MaxName, builder.SetName);

            // Sex changes which clothes, hair and voices exist, so it redraws every label.
            Action draw = null;
            var rows = ui.Row(p);
            ui.Button(rows, "Male", () => { builder.SetSex(Sex.Male); draw(); });
            ui.Button(rows, "Female", () => { builder.SetSex(Sex.Female); draw(); });

            var choices = new GameObject("Choices", typeof(RectTransform), typeof(UnityEngine.UI.VerticalLayoutGroup)).transform;
            choices.SetParent(p, false);
            var layout = choices.GetComponent<UnityEngine.UI.VerticalLayoutGroup>();
            layout.spacing = 8;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandHeight = false;

            draw = () =>
            {
                for (int i = choices.childCount - 1; i >= 0; i--) { var c = choices.GetChild(i).gameObject; c.SetActive(false); Destroy(c); }
                ui.Label(choices, "Body: " + builder.Profile.sex);
                ui.Picker(choices, "Clothes", () => Name(builder.Outfit), s => { builder.CycleOutfit(s); Preview(); });
                ui.Picker(choices, "Clothes color", () => builder.Profile.color == 0 ? "Original" : "Color " + builder.Profile.color, s => { builder.CycleColor(s); Preview(); });
                ui.Picker(choices, "Hair / hat", () => Name(builder.Hair), s => { builder.CycleHair(s); Preview(); });
                ui.Picker(choices, "Height", () => Mathf.RoundToInt(builder.Profile.height * 100) + "%", s => { builder.SetHeight(builder.Profile.height + s * 0.02f); Preview(); });
                ui.Picker(choices, "Voice", () => Name(builder.Voice), s => { builder.CycleVoice(s); PlayVoice(); });
                Preview();
            };
            draw();

            ui.Button(p, "Hear voice", PlayVoice);
            ui.Button(p, "Start adventure", () => { var c = builder.Build(); Close(); done(c); });
            ui.Button(p, "Back", () => { Close(); back(); });
            ui.FocusFirst();
        }

        static string Name(CharacterOption o) { return o == null ? "None" : o.Label; }

        void PlayVoice()
        {
            var v = catalog.FindVoice(builder.Profile.voiceId);
            if (v == null || v.clips == null || v.clips.Length == 0 || v.clips[0] == null) return;
            voice.Stop();
            voice.pitch = v.pitch;
            voice.PlayOneShot(v.clips[0]);
        }

        void Preview()
        {
            if (model != null) { model.SetActive(false); Destroy(model); }
            var outfit = catalog.FindOutfit(builder.Profile.outfitId);
            if (outfit == null || outfit.prefab == null) return;
            model = Instantiate(outfit.prefab, stand);
            model.transform.localPosition = Vector3.zero;
            model.transform.localScale = Vector3.one * builder.Profile.height;

            var material = CharacterCatalog.ColorFor(outfit, builder.Profile.color);
            if (material != null)
                foreach (var r in model.GetComponentsInChildren<SkinnedMeshRenderer>())
                {
                    var all = r.sharedMaterials;
                    for (int i = 0; i < all.Length; i++) all[i] = material;
                    r.sharedMaterials = all;
                }

            var animator = model.GetComponentInChildren<Animator>();
            if (animator != null) animator.runtimeAnimatorController = builder.Profile.sex == Sex.Male ? catalog.maleIdle : catalog.femaleIdle;

            var hair = catalog.FindHair(builder.Profile.hairId);
            if (hair == null || hair.prefab == null) return;
            foreach (var bone in model.GetComponentsInChildren<Transform>())
            {
                if (bone.name != "Head") continue;
                var h = Instantiate(hair.prefab, bone);
                h.transform.localPosition = hair.position;
                h.transform.localRotation = Quaternion.Euler(hair.rotation);
                break;
            }
        }

        void Close()
        {
            if (model != null) Destroy(model);
            model = null;
        }

        void Update()
        {
            if (model == null) return;
            var selected = UnityEngine.EventSystems.EventSystem.current?.currentSelectedGameObject;
            if (selected == null || selected.GetComponent<UnityEngine.UI.InputField>() == null)
            turn += (Input.GetKey(KeyCode.Q) ? 1f : Input.GetKey(KeyCode.E) ? -1f : 0f) * TurnSpeed * Time.deltaTime;
            model.transform.localRotation = Quaternion.Euler(0f, turn, 0f);
        }
    }
}
