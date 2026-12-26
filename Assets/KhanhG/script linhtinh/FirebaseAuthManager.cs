
using System;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;
using Firebase;
using Firebase.Auth;

public class FirebaseAuthManager : MonoBehaviour
{
    [Header("Input Fields")]
    public TMP_InputField emailInput;
    public TMP_InputField passwordInput;
    public TMP_InputField confirmPasswordInput;

    [Header("Message")]
    public TMP_Text messageText;

    private FirebaseAuth auth;
    private bool firebaseReady = false;
    private bool isProcessing = false;

    async void Start()
    {
        try
        {
            SetMessage("Connecting to Firebase...");

            DependencyStatus status =
                await FirebaseApp.CheckAndFixDependenciesAsync();

            if (status == DependencyStatus.Available)
            {
                auth = FirebaseAuth.DefaultInstance;
                firebaseReady = true;
                SetMessage("Firebase connected!");
            }
            else
            {
                SetMessage("Firebase dependency error: " + status);
            }
        }
        catch (Exception e)
        {
            SetMessage("Firebase connection failed!");
            Debug.LogException(e);
        }
    }

    // REGISTER
    public async void Register()
    {
        if (!firebaseReady || isProcessing) return;

        string email = emailInput.text.Trim();
        string password = passwordInput.text;
        string confirmPassword = confirmPasswordInput.text;

        if (string.IsNullOrEmpty(email) ||
            string.IsNullOrEmpty(password) ||
            string.IsNullOrEmpty(confirmPassword))
        {
            SetMessage("Please fill in all fields!");
            return;
        }

        if (password.Length < 6)
        {
            SetMessage("Password must be at least 6 characters!");
            return;
        }

        if (password != confirmPassword)
        {
            SetMessage("Passwords do not match!");
            return;
        }

        isProcessing = true;

        try
        {
            SetMessage("Creating account...");

            AuthResult result =
                await auth.CreateUserWithEmailAndPasswordAsync(
                    email, password);

            Debug.Log("Register successful: " + result.User.UserId);

            auth.SignOut();

            SetMessage("Register successful!");

            await Task.Delay(1000);

            SceneManager.LoadScene("LogIn");
        }
        catch (Exception e)
        {
            Debug.LogException(e);
            SetMessage("Registration failed!");
        }
        finally
        {
            isProcessing = false;
        }
    }

    // LOGIN
    public async void Login()
    {
        if (!firebaseReady || isProcessing) return;

        string email = emailInput.text.Trim();
        string password = passwordInput.text;

        if (string.IsNullOrEmpty(email) ||
            string.IsNullOrEmpty(password))
        {
            SetMessage("Please enter email and password!");
            return;
        }

        isProcessing = true;

        try
        {
            SetMessage("Logging in...");

            AuthResult result =
                await auth.SignInWithEmailAndPasswordAsync(
                    email, password);

            Debug.Log("Login successful: " + result.User.UserId);

            SetMessage("Login successful!");

            SceneManager.LoadScene("menu2");
        }
        catch (Exception e)
        {
            Debug.LogException(e);
            SetMessage("Login failed! Check email or password.");
        }
        finally
        {
            isProcessing = false;
        }
    }

    // LOGOUT
    public void Logout()
    {
        if (auth != null)
        {
            auth.SignOut();
            SceneManager.LoadScene("LogIn");
        }
    }

    private void SetMessage(string message)
    {
        if (messageText != null)
            messageText.text = message;

        Debug.Log(message);
    }
}
