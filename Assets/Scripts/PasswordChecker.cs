using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class PasswordChecker : MonoBehaviour
{
    public TMP_InputField passwordInput;  
    public Button confirmButton;          
    public string correctPassword = "5123"; 
    
    void Start()
    {
        confirmButton.onClick.AddListener(CheckPassword);
    }

    void CheckPassword()
    {
        if (passwordInput.text == correctPassword)
        {
            Debug.Log("✅ Right password entered!");
            FindObjectOfType<DetectiveBoardController>().UnlockSafe();
            
            passwordInput.text = "✅ It's Open!";
        }
        else
        {
            Debug.Log("❌ Wrong password entered!");
            passwordInput.text = "❌ Wrong password!";
            Invoke("ClearInput", 2f);
        }
    }

    void ClearInput()
    {
        passwordInput.text = "";
    }
}
