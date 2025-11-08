using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class NavigationPanel : MonoBehaviour
{
    [Header("按钮Setup")]
    public Button MainDigButton;
    public Button TreasureButton;
    public Button InventoryButton; // 🔧 修改：原商店按钮改为背包按钮
    public Button PersonalDressupButton; // 进入装扮界面按钮
    public Button PersonalYardButton; // 进入院子界面按钮
    

    private void Start()
    {
        SetButtonListener();
    }

    private void SetButtonListener()
    {
        MainDigButton.onClick.AddListener(OnMainDig);
        TreasureButton.onClick.AddListener(OnTreasure);
        InventoryButton.onClick.AddListener(OnInventory); // 🔧 修改：改为背包按钮
        PersonalDressupButton.onClick.AddListener(OnPersonalDressup);
        PersonalYardButton.onClick.AddListener(OnPersonalYard);
    }

    void OnMainDig()
    {
        SceneManager.LoadScene("主界面");
    }

    void OnTreasure()
    {
        SceneManager.LoadScene("宝物界面");
    }
    
    void OnInventory()
    {
        Debug.Log("[NavigationPanel] 背包按钮被点击，进入背包界面");
        SceneManager.LoadScene("背包界面"); // 🔧 修改：进入背包界面
    }
    
    void OnPersonalDressup()
    {
        SceneManager.LoadScene("装扮装配");
    }

    void OnPersonalYard()
    {
        SceneManager.LoadScene("院子界面");
    }
    
}
