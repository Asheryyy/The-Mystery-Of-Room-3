using UnityEngine;
using UnityEditor;

/// <summary>Tools → Chọn ngày → mở / khóa lại tất cả ngày ở menu (để test, không cần chơi lại từ đầu).</summary>
public static class MoKhoaNgay
{
    static readonly string[] Ngay = { "Ngay2", "Ngay3", "Dem3" };

    [MenuItem("Tools/Chọn ngày/Mở khóa tất cả ngày")]
    static void MoHet()
    {
        foreach (var n in Ngay) PlayerPrefs.SetInt("MoNgay_" + n, 1);
        PlayerPrefs.Save();
        Debug.Log("[Chọn ngày] Đã mở khóa tất cả ngày");
    }

    [MenuItem("Tools/Chọn ngày/Khóa lại tất cả ngày")]
    static void KhoaHet()
    {
        foreach (var n in Ngay) PlayerPrefs.DeleteKey("MoNgay_" + n);
        PlayerPrefs.Save();
        Debug.Log("[Chọn ngày] Đã khóa lại ngày 2, 3, đêm 3");
    }
}
