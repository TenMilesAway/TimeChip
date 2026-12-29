using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>厨房砧板/灶台状态与后台切菜、烹饪进度（关闭 KitchenView 后仍继续）。</summary>
public static class KitchenBackgroundWork
{
    public const float CutDurationSeconds = 3f;
    public const float CookDurationSeconds = 7f;
    public const int HearthMaterialSlotCount = 4;

    public static event Action WorkstationChanged;

    public static KitchenWorkstationState Workstation { get; private set; } = new KitchenWorkstationState();
    private static bool _resumePending;

    internal static void ResetSession()
    {
        KitchenBackgroundWorkRunner.StopSession();
        Workstation = new KitchenWorkstationState();
        _resumePending = false;
    }

    internal static void UseStation(KitchenWorkstationState saved)
    {
        ResetSession();
        Workstation = saved;
        _resumePending = true;
    }

    // 保存实际已完成的秒数。离线不烧糊，换局不沿用上一局的食物和协程。
    internal static void Resume()
    {
        if (!_resumePending) return;
        _resumePending = false;
        if (Workstation.Cutting || Workstation.Cooking || Workstation.HearthDishItemId > 0)
            Runner.Restore(Workstation);
    }

    public static bool IsCuttingInProgress => Runner != null && Runner.IsCuttingInProgress;

    public static bool IsCookingInProgress => Runner != null && Runner.IsCookingInProgress;

    public static float CuttingElapsedSeconds => Runner != null ? Runner.CuttingElapsedSeconds : 0f;

    public static float CookingElapsedSeconds => Runner != null ? Runner.CookingElapsedSeconds : 0f;

    public static bool IsDishSpoilInProgress => Runner != null && Runner.IsDishSpoilInProgress;

    public static float DishSpoilElapsedSeconds => Runner != null ? Runner.DishSpoilElapsedSeconds : 0f;

    public static float DishSpoilDurationSeconds => KitchenDishFreshnessRules.SpoilDelaySeconds;

    private static KitchenBackgroundWorkRunner Runner => KitchenBackgroundWorkRunner.EnsureInstance();

    public static void NotifyChanged()
    {
        WorkstationChanged?.Invoke();
    }

    public static bool TryStartCutting(cfg.Kitchen recipe)
    {
        if (recipe == null || IsCuttingInProgress)
        {
            return false;
        }

        if (Workstation.CutMatLeftItemId <= 0 || Workstation.CutMatRightItemId > 0)
        {
            return false;
        }

        Runner.StartCutting(recipe);
        return true;
    }

    public static bool TryStartCooking(cfg.Kitchen recipe, List<int> cookMaterialInputs)
    {
        if (recipe == null || !PlayerInfoManager.GetInstance().Kitchen.CanMake(recipe.OutputItemId) ||
            cookMaterialInputs == null ||
            cookMaterialInputs.Count < KitchenCookRecipeCatalog.MinCookMaterialCount ||
            IsCookingInProgress)
        {
            return false;
        }

        if (Workstation.HearthDishItemId > 0)
        {
            return false;
        }

        Runner.StartCooking(recipe, cookMaterialInputs);
        return true;
    }

    public static bool TryStartMishmashCooking(List<int> cookMaterialInputs)
    {
        if (cookMaterialInputs == null ||
            cookMaterialInputs.Count < KitchenCookRecipeCatalog.MinCookMaterialCount ||
            IsCookingInProgress)
        {
            return false;
        }

        if (Workstation.HearthDishItemId > 0)
        {
            return false;
        }

        Runner.StartMishmashCooking(cookMaterialInputs);
        return true;
    }

    public static void AbortCuttingForKitchenClose()
    {
        if (!IsCuttingInProgress)
        {
            return;
        }

        Runner.StopCutting();
    }

    public static void AbortCookingForKitchenClose()
    {
        if (!IsCookingInProgress)
        {
            return;
        }

        Runner.StopCooking();
    }

    internal static void RaiseChanged()
    {
        WorkstationChanged?.Invoke();
    }
}

[Serializable]
public sealed class KitchenWorkstationState
{
    public int CutMatLeftItemId;
    public int CutMatRightItemId;
    public int CutMatRightCount;

    // 老存档只保存了产物 ID，按当时的规则领取已切好的材料。
    public int PendingCutCount => CutMatRightItemId <= 0 ? 0 :
        CutMatRightCount > 0 ? CutMatRightCount : CutMatRightItemId == 7107 ? 3 : 1;
    public int[] HearthMatSlotItemIds = new int[KitchenBackgroundWork.HearthMaterialSlotCount];
    public int HearthDishItemId;
    public bool Cutting;
    public bool Cooking;
    public float CutSeconds;
    public float CookSeconds;
    public float SpoilSeconds;
    public bool UsedRiverFish;

    public KitchenWorkstationState Copy()
    {
        var copy = (KitchenWorkstationState)MemberwiseClone();
        copy.HearthMatSlotItemIds = new int[KitchenBackgroundWork.HearthMaterialSlotCount];
        if (HearthMatSlotItemIds != null)
            Array.Copy(HearthMatSlotItemIds, copy.HearthMatSlotItemIds,
                Mathf.Min(HearthMatSlotItemIds.Length, copy.HearthMatSlotItemIds.Length));
        return copy;
    }
}

public sealed class KitchenBackgroundWorkRunner : MonoBehaviour
{
    private static KitchenBackgroundWorkRunner _instance;

    private Coroutine _cutCoroutine;
    private Coroutine _cookCoroutine;
    private Coroutine _dishSpoilCoroutine;
    private int _cookOutputOverrideItemId;

    public bool IsCuttingInProgress { get; private set; }
    public bool IsCookingInProgress { get; private set; }
    public float CuttingElapsedSeconds { get; private set; }
    public float CookingElapsedSeconds { get; private set; }
    public bool IsDishSpoilInProgress { get; private set; }
    public float DishSpoilElapsedSeconds { get; private set; }

    public static KitchenBackgroundWorkRunner EnsureInstance()
    {
        if (_instance != null)
        {
            return _instance;
        }

        GameObject host = new GameObject(nameof(KitchenBackgroundWorkRunner));
        DontDestroyOnLoad(host);
        _instance = host.AddComponent<KitchenBackgroundWorkRunner>();
        return _instance;
    }

    internal static void StopSession()
    {
        if (_instance == null) return;
        _instance.StopAllCoroutines();
        _instance._cutCoroutine = _instance._cookCoroutine = _instance._dishSpoilCoroutine = null;
        _instance.IsCuttingInProgress = _instance.IsCookingInProgress = _instance.IsDishSpoilInProgress = false;
        _instance.CuttingElapsedSeconds = _instance.CookingElapsedSeconds = _instance.DishSpoilElapsedSeconds = 0f;
        _instance._cookOutputOverrideItemId = 0;
    }

    internal void Restore(KitchenWorkstationState state)
    {
        if (state.Cutting && KitchenCutRecipeCatalog.TryGetRecipeForInput(state.CutMatLeftItemId, out var cut))
        {
            CuttingElapsedSeconds = Mathf.Clamp(state.CutSeconds, 0, KitchenBackgroundWork.CutDurationSeconds);
            _cutCoroutine = StartCoroutine(RunCuttingRoutine(cut));
        }
        if (state.Cooking && KitchenCookRecipeCatalog.HasMinimumCookMaterials(state.HearthMatSlotItemIds, out var placed))
        {
            CookingElapsedSeconds = Mathf.Clamp(state.CookSeconds, 0, KitchenBackgroundWork.CookDurationSeconds);
            bool valid = KitchenCookRecipeCatalog.TryMatchCookRecipe(state.HearthMatSlotItemIds, out var recipe, out var aligned);
            _cookOutputOverrideItemId = valid ? 0 : KitchenCookRecipeCatalog.MishmashDishItemId;
            _cookCoroutine = StartCoroutine(RunCookingRoutine(recipe, valid ? aligned : placed));
        }
        else StartDishSpoilTimerIfNeeded();
    }

    public void StartCutting(cfg.Kitchen recipe)
    {
        StopCutting();
        CuttingElapsedSeconds = 0f;
        _cutCoroutine = StartCoroutine(RunCuttingRoutine(recipe));
    }

    public void StartCooking(cfg.Kitchen recipe, List<int> cookMaterialInputs)
    {
        StopCooking();
        CookingElapsedSeconds = 0f;
        _cookOutputOverrideItemId = 0;
        _cookCoroutine = StartCoroutine(RunCookingRoutine(recipe, cookMaterialInputs));
    }

    public void StartMishmashCooking(List<int> cookMaterialInputs)
    {
        StopCooking();
        CookingElapsedSeconds = 0f;
        _cookOutputOverrideItemId = KitchenCookRecipeCatalog.MishmashDishItemId;
        _cookCoroutine = StartCoroutine(RunCookingRoutine(null, cookMaterialInputs));
    }

    public void StopCutting()
    {
        if (_cutCoroutine != null)
        {
            StopCoroutine(_cutCoroutine);
            _cutCoroutine = null;
        }

        IsCuttingInProgress = false;
        CuttingElapsedSeconds = 0f;
    }

    public void StopCooking()
    {
        if (_cookCoroutine != null)
        {
            StopCoroutine(_cookCoroutine);
            _cookCoroutine = null;
        }

        IsCookingInProgress = false;
        CookingElapsedSeconds = 0f;
        _cookOutputOverrideItemId = 0;
    }

    private IEnumerator RunCuttingRoutine(cfg.Kitchen recipe)
    {
        IsCuttingInProgress = true;
        KitchenBackgroundWork.Workstation.Cutting = true;
        KitchenBackgroundWork.RaiseChanged();

        while (CuttingElapsedSeconds < KitchenBackgroundWork.CutDurationSeconds)
        {
            CuttingElapsedSeconds += Time.deltaTime;
            KitchenBackgroundWork.Workstation.CutSeconds = CuttingElapsedSeconds;
            KitchenBackgroundWork.RaiseChanged();
            yield return null;
        }

        KitchenWorkstationState state = KitchenBackgroundWork.Workstation;
        int inputItemId = state.CutMatLeftItemId;
        List<int> inputs = new List<int>(1) { inputItemId };
        PlayerInfoManager playerInfoManager = PlayerInfoManager.GetInstance();
        int outputItemId = KitchenRecipeResolver.ResolveOutputItemId(
            recipe,
            inputs,
            $"Kitchen.Cut.{playerInfoManager.CurrentAge}.{playerInfoManager.CurrentMonth}.{inputItemId}");

        state.Cutting = false;
        state.CutSeconds = 0;
        state.CutMatLeftItemId = 0;
        state.CutMatRightItemId = outputItemId;
        state.CutMatRightCount = Mathf.Max(1, recipe.CutOutputCount);
        IsCuttingInProgress = false;
        CuttingElapsedSeconds = 0f;
        _cutCoroutine = null;
        KitchenBackgroundWork.RaiseChanged();
        GameManager.Audio.Play(AudioDefine.SFXBuy);
    }

    private IEnumerator RunCookingRoutine(cfg.Kitchen recipe, List<int> cookMaterialInputs)
    {
        IsCookingInProgress = true;
        KitchenBackgroundWork.Workstation.Cooking = true;
        KitchenBackgroundWork.RaiseChanged();

        while (CookingElapsedSeconds < KitchenBackgroundWork.CookDurationSeconds)
        {
            CookingElapsedSeconds += Time.deltaTime;
            KitchenBackgroundWork.Workstation.CookSeconds = CookingElapsedSeconds;
            KitchenBackgroundWork.RaiseChanged();
            yield return null;
        }

        KitchenWorkstationState state = KitchenBackgroundWork.Workstation;
        int outputItemId;
        if (_cookOutputOverrideItemId > 0)
        {
            outputItemId = _cookOutputOverrideItemId;
        }
        else
        {
            PlayerInfoManager playerInfoManager = PlayerInfoManager.GetInstance();
            outputItemId = KitchenRecipeResolver.ResolveOutputItemId(
                recipe,
                cookMaterialInputs,
                $"Kitchen.Cook.{playerInfoManager.CurrentAge}.{playerInfoManager.CurrentMonth}.{recipe.Id}.{playerInfoManager.Kitchen.cookSerial++}");
        }

        _cookOutputOverrideItemId = 0;

        for (int i = 0; i < state.HearthMatSlotItemIds.Length; i++)
        {
            state.HearthMatSlotItemIds[i] = 0;
        }

        var kitchen = PlayerInfoManager.GetInstance().Kitchen;
        state.UsedRiverFish = false;
        foreach (int itemId in cookMaterialInputs)
        {
            if (kitchen.UseCutFish(itemId)) state.UsedRiverFish = true;
        }
        state.Cooking = false;
        state.CookSeconds = state.SpoilSeconds = 0;
        state.HearthDishItemId = outputItemId;
        IsCookingInProgress = false;
        CookingElapsedSeconds = 0f;
        _cookCoroutine = null;
        KitchenBackgroundWork.RaiseChanged();
        GameManager.Audio.Play(AudioDefine.SFXBuy);
        StartDishSpoilTimerIfNeeded();
    }

    private void StartDishSpoilTimerIfNeeded()
    {
        StopDishSpoilTimer();
        KitchenWorkstationState state = KitchenBackgroundWork.Workstation;
        if (!KitchenDishFreshnessRules.CanSpoilOnHearth(state.HearthDishItemId))
        {
            return;
        }

        _dishSpoilCoroutine = StartCoroutine(RunDishSpoilRoutine());
    }

    private void StopDishSpoilTimer()
    {
        if (_dishSpoilCoroutine != null)
        {
            StopCoroutine(_dishSpoilCoroutine);
            _dishSpoilCoroutine = null;
        }

        IsDishSpoilInProgress = false;
        DishSpoilElapsedSeconds = 0f;
    }

    private IEnumerator RunDishSpoilRoutine()
    {
        IsDishSpoilInProgress = true;
        DishSpoilElapsedSeconds = KitchenBackgroundWork.Workstation.SpoilSeconds;
        KitchenBackgroundWork.RaiseChanged();

        while (DishSpoilElapsedSeconds < KitchenDishFreshnessRules.SpoilDelaySeconds)
        {
            KitchenWorkstationState state = KitchenBackgroundWork.Workstation;
            int dishId = state.HearthDishItemId;
            if (dishId <= 0 || !KitchenDishFreshnessRules.CanSpoilOnHearth(dishId))
            {
                IsDishSpoilInProgress = false;
                DishSpoilElapsedSeconds = 0f;
                _dishSpoilCoroutine = null;
                KitchenBackgroundWork.RaiseChanged();
                yield break;
            }

            DishSpoilElapsedSeconds += Time.deltaTime;
            state.SpoilSeconds = DishSpoilElapsedSeconds;
            KitchenBackgroundWork.RaiseChanged();
            yield return null;
        }

        KitchenWorkstationState ws = KitchenBackgroundWork.Workstation;
        if (KitchenDishFreshnessRules.CanSpoilOnHearth(ws.HearthDishItemId))
        {
            ws.HearthDishItemId = KitchenDishFreshnessRules.StaleDishItemId;
        }

        IsDishSpoilInProgress = false;
        DishSpoilElapsedSeconds = 0f;
        _dishSpoilCoroutine = null;
        KitchenBackgroundWork.RaiseChanged();
    }
}
