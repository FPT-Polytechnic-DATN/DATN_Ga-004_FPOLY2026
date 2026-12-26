
using UnityEngine;
using UnityEngine.SceneManagement;
using Firebase;
using Firebase.Auth;

public class MenuNavigation : MonoBehaviour
{
    [Header("Scene Names")]
    public string loginScene = "LogIn";
    public string registerScene = "SIGN IN";
    public string menuScene = "menu";

    private FirebaseAuth auth;

    void Start()
    {
        auth = FirebaseAuth.DefaultInstance;
    }

    // Nút LOG IN
    public void OpenLogin()
    {
        SceneManager.LoadScene(loginScene);
    }

    // Nút SIGN IN
    public void OpenRegister()
    {
        SceneManager.LoadScene(registerScene);
    }

    // Nút LOG OUT
    public void Logout()
    {
        if (auth != null)
        {
            auth.SignOut();
            Debug.Log("Logout successful!");
        }

        SceneManager.LoadScene(menuScene);
    }

    // Thoát game
    public void QuitGame()
    {
        Application.Quit();
    }
}
