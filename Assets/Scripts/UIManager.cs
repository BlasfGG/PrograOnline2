using UnityEngine;
using UnityEngine.UI;

public class UIManager : MonoBehaviour
{
    [Header("Botones")]
    public Button registerButton;
    public Button loginButton;
    public Button uploadButton;
    public Button getDataButton;

    void Start()
    {
        registerButton.onClick.AddListener(() => PlayFabManager.Instance.Register());
        loginButton.onClick.AddListener(() => PlayFabManager.Instance.Login());
    }
}