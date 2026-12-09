using UnityEngine;

/// <summary>
/// Persistent spendable coin balance. Campaign score remains a separate value.
/// </summary>
public static class PlayerWallet
{
    private const string BalanceKey = "CoinCollector_WalletBalance";

    public static int Balance => Mathf.Max(0, PlayerPrefs.GetInt(BalanceKey, 0));

    public static void AddCoins(int amount)
    {
        if (amount <= 0)
        {
            return;
        }

        int balance = Balance;
        PlayerPrefs.SetInt(BalanceKey, balance > int.MaxValue - amount ? int.MaxValue : balance + amount);
        PlayerPrefs.Save();
    }

    public static bool TrySpendCoins(int amount)
    {
        if (amount <= 0 || Balance < amount)
        {
            return false;
        }

        PlayerPrefs.SetInt(BalanceKey, Balance - amount);
        PlayerPrefs.Save();
        return true;
    }

    public static void SetBalance(int amount)
    {
        PlayerPrefs.SetInt(BalanceKey, Mathf.Max(0, amount));
        PlayerPrefs.Save();
    }
}
