using UnityEngine;
using UnityEngine.UI;

public class DataShow : MonoBehaviour
{
    [SerializeField] private Text energyText;
    [SerializeField] private Text moneyText;
    [SerializeField] private Text playMonthText;
    [SerializeField] private Text playDayText;

    private void Update()
    {
        var data = GameDataManager.Instance.currentData;
        energyText.text = data.energy.ToString();
        moneyText.text = $"£¤{data.money}";
        playMonthText.text = $"{data.playMonth}ÔÂ";
        playDayText.text = data.playDay.ToString();
    }
}
