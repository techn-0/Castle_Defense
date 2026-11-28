using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class GateDefenseTrial : MonoBehaviour
{
    [SerializeField] WaveManager waves;
    [SerializeField] Spike mainTrap;
    [SerializeField] Camera boardCamera;
    [SerializeField] TMP_Text forecast;
    [SerializeField] TMP_Text status;
    [SerializeField] TMP_Text hint;
    [SerializeField] TMP_Text mainGateLabel;
    [SerializeField] TMP_Text waterGateLabel;
    [SerializeField] Button supplyButton;
    [SerializeField] TMP_Text supplyButtonLabel;
    [SerializeField] Button archerButton;
    [SerializeField] TMP_Text archerButtonLabel;
    [SerializeField] TMP_Text archerSiteLabel;
    [SerializeField] GateArcherTower archerTower;

    const int SupplyCost = 120;
    const int ArcherCost = 115;
    const int SuppliedCapacity = 24;
    const float ManualReloadRange = 1.8f;

    int manualCapacity;
    bool hasSupply;
    float manualReloadReady;

    void Awake()
    {
        manualCapacity = mainTrap.durability;
        waves.PreparingNextWave += ReloadFromSupply;
        supplyButton.onClick.AddListener(BuySupply);
        archerButton.onClick.AddListener(BuyArcherTower);
    }

    void OnDestroy()
    {
        waves.PreparingNextWave -= ReloadFromSupply;
        supplyButton.onClick.RemoveListener(BuySupply);
        archerButton.onClick.RemoveListener(BuyArcherTower);
    }

    void LateUpdate()
    {
        boardCamera.orthographicSize = Mathf.Max(13.7f, 20.5f / boardCamera.aspect);
        var player = Player.I.transform;
        var position = player.position;
        position.x = Mathf.Clamp(position.x, -14.75f, 17.25f);
        position.y = Mathf.Clamp(position.y, -8.75f, 10.5f);
        player.position = position;

        bool canAct = GameManager.I.IsPlaying && Time.timeScale > 0f;
        bool nearTrap = ((Vector2)(position - mainTrap.transform.position)).sqrMagnitude
            <= ManualReloadRange * ManualReloadRange;
        if (canAct && nearTrap && Input.GetKeyDown(KeyCode.R)) TryManualReload();
        UpdateDisplay(canAct, nearTrap);
    }

    bool InvestmentOpen => GameManager.I.IsPlaying && Time.timeScale > 0f
        && waves.WaveNumber == 3 && !waves.WaveActive;

    bool HasArchers => archerTower.gameObject.activeSelf;

    void TryManualReload()
    {
        if (Time.time < manualReloadReady) return;
        if (mainTrap.Reload(manualCapacity)) manualReloadReady = Time.time + 1.5f;
    }

    void BuySupply()
    {
        if (!InvestmentOpen || hasSupply || !Economy.I.TrySpend(SupplyCost)) return;
        hasSupply = true;
        ReloadFromSupply();
    }

    void BuyArcherTower()
    {
        if (!InvestmentOpen || HasArchers || !Economy.I.TrySpend(ArcherCost)) return;
        archerTower.gameObject.SetActive(true);
        EffectsUtil.SpawnBurst(archerTower.transform.position, new Color32(163, 234, 237, 255));
    }

    void ReloadFromSupply()
    {
        if (hasSupply) mainTrap.Reload(SuppliedCapacity);
    }

    void UpdateDisplay(bool canAct, bool nearTrap)
    {
        int wave = Mathf.Clamp(waves.WaveActive ? waves.WaveNumber : waves.WaveNumber + 1, 1, waves.TotalWaves);
        bool mainGateOpen = wave != 2;
        bool waterGateOpen = wave != 1;
        string route = wave == 1 ? "정문" : wave == 2 ? "수문" : "정문 + 수문";
        string phase = waves.WaveActive ? "전투 중" : $"준비 {Mathf.CeilToInt(waves.PrepTimeRemaining)}초";
        forecast.text = $"<color=#D5B781>{wave} / {waves.TotalWaves} 웨이브</color>     {route}     {phase}";
        status.text = $"내성 {Mathf.Max(0, CastleHealth.I.Hp)}/{CastleHealth.I.maxHp}     <color=#D5B781>{Economy.I.gold} G</color>";
        mainGateLabel.color = mainGateOpen ? new Color32(255, 214, 151, 255) : new Color32(169, 156, 139, 255);
        waterGateLabel.color = waterGateOpen ? new Color32(163, 234, 237, 255) : new Color32(135, 163, 165, 255);

        string instruction = wave switch
        {
            1 => "정문 방책이 적을 가시 덫으로 돌려보냅니다.",
            2 => "덫 옆에서 R로 보충하고, 수문에서 폭발 화살로 적을 막으세요.",
            3 => "두 입구가 열립니다. 덫을 보충하거나 정문에 직접 합류하세요.",
            _ when hasSupply => "보급소가 정문을 맡습니다. 지휘관은 수문을 지키세요.",
            _ when HasArchers => "궁수탑이 수문을 맡습니다. 정문 덫은 가까이에서 R로 보충하세요.",
            _ when waves.WaveActive => "덫을 보충하며 두 입구를 지키세요.",
            _ => "자동 방어를 맡길 입구를 고르세요. 다른 입구는 직접 지킵니다.",
        };
        int capacity = hasSupply ? SuppliedCapacity : manualCapacity;
        string trapStatus = mainTrap.durability == 0 ? "소진" : $"{mainTrap.durability}/{capacity}";
        string action = nearTrap && mainTrap.durability < manualCapacity ? "  /  R 보충" : "";
        string controls = waves.WaveActive ? "WASD 이동 / 1 방책 / 2 덫" : "WASD 이동 / Enter 웨이브 시작";
        hint.text = $"{instruction}\n<color=#D5B781>정문 덫 {trapStatus}{action}</color>     {controls}";

        bool shopping = InvestmentOpen && canAct;
        supplyButton.gameObject.SetActive(hasSupply || shopping);
        supplyButton.interactable = shopping && !hasSupply && Economy.I.gold >= SupplyCost;
        supplyButtonLabel.text = hasSupply ? "정문 보급 중" : $"정문 보급소  {SupplyCost} G";
        archerButton.gameObject.SetActive(HasArchers || shopping);
        archerButton.interactable = shopping && !HasArchers && Economy.I.gold >= ArcherCost;
        archerButtonLabel.text = HasArchers ? "수문 엄호 중" : $"수문 궁수탑  {ArcherCost} G";
        archerSiteLabel.gameObject.SetActive(HasArchers || shopping);
        archerSiteLabel.text = HasArchers ? "궁수탑 가동" : "궁수탑 자리";
    }
}
