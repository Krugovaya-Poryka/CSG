using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

public static class BattleSession
{
    public static bool Active { get; private set; }

    public static HeroController AttackerHero { get; private set; }
    public static HeroController DefenderHero { get; private set; }

    public static HeroArmy AttackerArmy { get; private set; }
    public static HeroArmy DefenderArmy { get; private set; }

    public static NeutralArmy NeutralTarget { get; private set; }


    private static bool battleFinished;

    private static Scene mapScene;


    private static readonly List<Camera> disabledCameras =
        new List<Camera>();

    private static readonly List<Canvas> disabledCanvases =
        new List<Canvas>();

    private static readonly List<EventSystem> disabledEventSystems =
        new List<EventSystem>();

    private static readonly List<AudioListener> disabledAudioListeners =
        new List<AudioListener>();

    private static readonly List<Renderer> disabledRenderers =
        new List<Renderer>();

    private static readonly List<Collider2D> disabledColliders =
        new List<Collider2D>();


    public static void StartNeutralBattle(
        HeroController attacker,
        NeutralArmy neutral)
    {
        if (Active)
        {
            Debug.LogWarning(
                "BattleSession: battle already active."
            );

            return;
        }


        if (attacker == null)
        {
            Debug.LogError(
                "BattleSession: attacker is null."
            );

            return;
        }


        if (attacker.army == null)
        {
            Debug.LogError(
                "BattleSession: attacker has no HeroArmy."
            );

            return;
        }


        if (neutral == null)
        {
            Debug.LogError(
                "BattleSession: neutral army is null."
            );

            return;
        }


        if (neutral.army == null)
        {
            Debug.LogError(
                "BattleSession: neutral has no HeroArmy."
            );

            return;
        }


        if (!HasLivingUnits(attacker.army))
        {
            StrategyHUD.Notify(
                "Hero has no creatures to fight with."
            );

            return;
        }


        if (!HasLivingUnits(neutral.army))
        {
            neutral.MarkDefeated();

            return;
        }


        Active = true;
        battleFinished = false;


        AttackerHero =
            attacker;

        DefenderHero =
            null;


        AttackerArmy =
            attacker.army;

        DefenderArmy =
            neutral.army;


        NeutralTarget =
            neutral;


        mapScene =
            attacker.gameObject.scene;


        attacker.CancelPreview();


        SceneManager.sceneLoaded -=
            OnBattleSceneLoaded;

        SceneManager.sceneLoaded +=
            OnBattleSceneLoaded;


        Debug.Log(
            "BattleSession: loading BattleScene."
        );


        SceneManager.LoadSceneAsync(
            "BattleScene",
            LoadSceneMode.Additive
        );
    }


    public static void StartHeroBattle(
        HeroController attacker,
        HeroController defender)
    {
        if (Active)
        {
            Debug.LogWarning(
                "BattleSession: battle already active."
            );

            return;
        }


        if (attacker == null ||
            defender == null)
        {
            Debug.LogError(
                "BattleSession: hero battle participant is null."
            );

            return;
        }


        if (attacker.army == null ||
            defender.army == null)
        {
            Debug.LogError(
                "BattleSession: hero has no HeroArmy."
            );

            return;
        }


        if (!HasLivingUnits(attacker.army))
        {
            StrategyHUD.Notify(
                "Attacking hero has no army."
            );

            return;
        }


        if (!HasLivingUnits(defender.army))
        {
            RemoveHero(
                defender
            );

            return;
        }


        Active = true;
        battleFinished = false;


        AttackerHero =
            attacker;

        DefenderHero =
            defender;


        AttackerArmy =
            attacker.army;

        DefenderArmy =
            defender.army;


        NeutralTarget =
            null;


        mapScene =
            attacker.gameObject.scene;


        attacker.CancelPreview();
        defender.CancelPreview();


        SceneManager.sceneLoaded -=
            OnBattleSceneLoaded;

        SceneManager.sceneLoaded +=
            OnBattleSceneLoaded;


        Debug.Log(
            "BattleSession: loading hero battle."
        );


        SceneManager.LoadSceneAsync(
            "BattleScene",
            LoadSceneMode.Additive
        );
    }


    private static void OnBattleSceneLoaded(
        Scene scene,
        LoadSceneMode mode)
    {
        if (!Active)
            return;


        if (scene.name != "BattleScene")
            return;


        SceneManager.sceneLoaded -=
            OnBattleSceneLoaded;


        DisableMapPresentation();


        SceneManager.SetActiveScene(
            scene
        );


        Debug.Log(
            "BattleSession: BattleScene active."
        );
    }


    private static void DisableMapPresentation()
    {
        disabledCameras.Clear();
        disabledCanvases.Clear();
        disabledEventSystems.Clear();
        disabledAudioListeners.Clear();
        disabledRenderers.Clear();
        disabledColliders.Clear();


        if (!mapScene.IsValid() ||
            !mapScene.isLoaded)
        {
            Debug.LogWarning(
                "BattleSession: Map scene invalid."
            );

            return;
        }


        GameObject[] roots =
            mapScene.GetRootGameObjects();


        foreach (GameObject root in roots)
        {
            if (root == null)
                continue;


            Camera[] cameras =
                root.GetComponentsInChildren<Camera>(
                    true
                );


            foreach (Camera camera in cameras)
            {
                if (camera != null &&
                    camera.enabled)
                {
                    camera.enabled =
                        false;

                    disabledCameras.Add(
                        camera
                    );
                }
            }


            Canvas[] canvases =
                root.GetComponentsInChildren<Canvas>(
                    true
                );


            foreach (Canvas canvas in canvases)
            {
                if (canvas != null &&
                    canvas.enabled)
                {
                    canvas.enabled =
                        false;

                    disabledCanvases.Add(
                        canvas
                    );
                }
            }


            EventSystem[] eventSystems =
                root.GetComponentsInChildren<EventSystem>(
                    true
                );


            foreach (EventSystem eventSystem
                     in eventSystems)
            {
                if (eventSystem != null &&
                    eventSystem.enabled)
                {
                    eventSystem.enabled =
                        false;

                    disabledEventSystems.Add(
                        eventSystem
                    );
                }
            }


            AudioListener[] listeners =
                root.GetComponentsInChildren<AudioListener>(
                    true
                );


            foreach (AudioListener listener
                     in listeners)
            {
                if (listener != null &&
                    listener.enabled)
                {
                    listener.enabled =
                        false;

                    disabledAudioListeners.Add(
                        listener
                    );
                }
            }


            Renderer[] renderers =
                root.GetComponentsInChildren<Renderer>(
                    true
                );


            foreach (Renderer renderer
                     in renderers)
            {
                if (renderer != null &&
                    renderer.enabled)
                {
                    renderer.enabled =
                        false;

                    disabledRenderers.Add(
                        renderer
                    );
                }
            }


            Collider2D[] colliders =
                root.GetComponentsInChildren<Collider2D>(
                    true
                );


            foreach (Collider2D collider
                     in colliders)
            {
                if (collider != null &&
                    collider.enabled)
                {
                    collider.enabled =
                        false;

                    disabledColliders.Add(
                        collider
                    );
                }
            }
        }


        Debug.Log(
            "BattleSession: Map presentation disabled."
        );
    }


    private static void RestoreMapPresentation()
    {
        foreach (Camera camera
                 in disabledCameras)
        {
            if (camera != null)
                camera.enabled = true;
        }


        foreach (Canvas canvas
                 in disabledCanvases)
        {
            if (canvas != null)
                canvas.enabled = true;
        }


        foreach (EventSystem eventSystem
                 in disabledEventSystems)
        {
            if (eventSystem != null)
                eventSystem.enabled = true;
        }


        foreach (AudioListener listener
                 in disabledAudioListeners)
        {
            if (listener != null)
                listener.enabled = true;
        }


        foreach (Renderer renderer
                 in disabledRenderers)
        {
            if (renderer != null)
                renderer.enabled = true;
        }


        foreach (Collider2D collider
                 in disabledColliders)
        {
            if (collider != null)
                collider.enabled = true;
        }


        disabledCameras.Clear();
        disabledCanvases.Clear();
        disabledEventSystems.Clear();
        disabledAudioListeners.Clear();
        disabledRenderers.Clear();
        disabledColliders.Clear();


        Debug.Log(
            "BattleSession: Map presentation restored."
        );
    }


    public static void FinishBattle(
        BattleOutcome outcome)
    {
        if (!Active)
            return;


        if (battleFinished)
            return;


        battleFinished =
            true;


        bool attackerWon =
            outcome ==
            BattleOutcome.Victory;


        Debug.Log(
            "BattleSession: battle finished: " +
            outcome
        );


        if (NeutralTarget != null)
        {
            if (attackerWon)
            {
                if (AttackerHero != null)
                {
                    AttackerHero.experience +=
                        100;
                }


                NeutralTarget
                    .MarkDefeated();
            }
            else
            {
                RemoveHero(
                    AttackerHero
                );
            }
        }
        else if (DefenderHero != null)
        {
            if (attackerWon)
            {
                if (AttackerHero != null)
                {
                    AttackerHero.experience +=
                        100;
                }


                RemoveHero(
                    DefenderHero
                );
            }
            else
            {
                if (DefenderHero != null)
                {
                    DefenderHero.experience +=
                        100;
                }


                RemoveHero(
                    AttackerHero
                );
            }
        }


        if (TeamManager.Instance != null)
        {
            TeamManager.Instance
                .CheckVictory();
        }
    }


    public static void CloseBattle()
    {
        if (!Active)
            return;


        Scene battleScene =
            SceneManager.GetSceneByName(
                "BattleScene"
            );


        if (mapScene.IsValid() &&
            mapScene.isLoaded)
        {
            SceneManager.SetActiveScene(
                mapScene
            );
        }


        RestoreMapPresentation();


        if (battleScene.IsValid() &&
            battleScene.isLoaded)
        {
            SceneManager.UnloadSceneAsync(
                battleScene
            );
        }


        SceneManager.sceneLoaded -=
            OnBattleSceneLoaded;


        Active =
            false;

        battleFinished =
            false;


        AttackerHero =
            null;

        DefenderHero =
            null;


        AttackerArmy =
            null;

        DefenderArmy =
            null;


        NeutralTarget =
            null;


        mapScene =
            default;


        Debug.Log(
            "BattleSession: returned to Map."
        );
    }


    private static bool HasLivingUnits(
        HeroArmy army)
    {
        if (army == null ||
            army.slots == null)
        {
            return false;
        }


        foreach (ArmySlot slot
                 in army.slots)
        {
            if (slot.unitData != null &&
                slot.count > 0)
            {
                return true;
            }
        }


        return false;
    }


    private static void RemoveHero(
        HeroController hero)
    {
        if (hero == null)
            return;


        hero.CancelPreview();


        if (HeroSelectionManager.Instance != null &&
            HeroSelectionManager.Instance.selectedHero ==
            hero)
        {
            HeroSelectionManager.Instance
                .SelectHero(
                    null
                );
        }


        if (TeamManager.Instance != null)
        {
            TeamManager.Instance
                .UnregisterHero(
                    hero
                );
        }


        Object.Destroy(
            hero.gameObject
        );
    }
}