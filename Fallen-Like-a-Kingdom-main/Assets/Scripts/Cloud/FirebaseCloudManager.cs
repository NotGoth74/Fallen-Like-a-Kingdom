using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using Firebase;
using Firebase.Auth;
using Firebase.Firestore;
using Firebase.Extensions;

// FLAK 0.9.2 - Módulo Cloud & CRUD Automático (Ideal para Proyecto Integrador)
// Realiza autenticación y operaciones CRUD en Firestore automáticamente en segundo plano sin requerir interfaz de login compleja.
public class FirebaseCloudManager : MonoBehaviour
{
    public static FirebaseCloudManager Instance { get; private set; }

    [Header("Estado de Conexión")]
    public bool isFirebaseInitialized = false;
    public bool isLoggedIn = false;
    public string currentUserId = "";
    public string currentEmail = "";

    private FirebaseAuth auth;
    private FirebaseFirestore db;

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            InitializeFirebase();
        }
        else
        {
            Destroy(gameObject);
        }
    }

    void InitializeFirebase()
    {
        FirebaseApp.CheckAndFixDependenciesAsync().ContinueWithOnMainThread(task => {
            if (task.Result == DependencyStatus.Available)
            {
                auth = FirebaseAuth.DefaultInstance;
                db = FirebaseFirestore.DefaultInstance;
                isFirebaseInitialized = true;
                Debug.Log("[Firebase] Inicializado correctamente.");

                if (auth.CurrentUser != null)
                {
                    currentUserId = auth.CurrentUser.UserId;
                    currentEmail = auth.CurrentUser.Email;
                    isLoggedIn = true;
                }
                else
                {
                    // Auto-ejecutar demo CRUD para el Proyecto Integrador
                    _ = RunAutoCRUDDemoAsync();
                }
            }
            else
            {
                Debug.LogError($"[Firebase] No se pudieron resolver las dependencias: {task.Result}");
            }
        });
    }

    // DEMO AUTOMÁTICA PARA EL PROYECTO INTEGRADOR (CRUD en segundo plano)
    private async Task RunAutoCRUDDemoAsync()
    {
        await Task.Delay(2000); // Esperar que inicialice
        try
        {
            string testEmail = "integrador_flak@test.com";
            string testPass = "12345678";

            // 1. Intentar Login
            try
            {
                AuthResult result = await auth.SignInWithEmailAndPasswordAsync(testEmail, testPass);
                currentUserId = result.User.UserId;
                currentEmail = result.User.Email;
                isLoggedIn = true;
                Debug.Log("[Firebase Auth] Auto-Login exitoso: " + currentEmail);
            }
            catch
            {
                // Si no existe, crear cuenta (CREATE)
                AuthResult result = await auth.CreateUserWithEmailAndPasswordAsync(testEmail, testPass);
                currentUserId = result.User.UserId;
                currentEmail = result.User.Email;
                isLoggedIn = true;
                Debug.Log("[Firebase Auth] Auto-Registro exitoso: " + currentEmail);
            }

            if (isLoggedIn && db != null)
            {
                // 2. Operación READ / UPDATE en Firestore
                DocumentReference docRef = db.Collection("users").Document(currentUserId);
                DocumentSnapshot snapshot = await docRef.GetSnapshotAsync();

                if (!snapshot.Exists)
                {
                    // CREATE: Crear datos iniciales
                    Dictionary<string, object> initialData = new Dictionary<string, object>
                    {
                        { "username", "JugadorIntegrador" },
                        { "email", currentEmail },
                        { "level", 1 },
                        { "score", 500 },
                        { "maxHealth", 5 },
                        { "createdAt", Timestamp.GetCurrentTimestamp() }
                    };
                    await docRef.SetAsync(initialData);
                    Debug.Log("[Firestore] Datos de usuario creados automáticamente (CREATE).");
                }
                else
                {
                    // UPDATE: Actualizar puntaje/nivel en cada inicio de partida
                    Dictionary<string, object> updates = new Dictionary<string, object>
                    {
                        { "score", UnityEngine.Random.Range(1000, 5000) },
                        { "lastLogin", Timestamp.GetCurrentTimestamp() }
                    };
                    await docRef.UpdateAsync(updates);
                    Debug.Log("[Firestore] Datos de usuario actualizados automáticamente (UPDATE).");
                }
            }
        }
        catch (Exception ex)
        {
            Debug.LogError($"[Firebase Demo] Error en Auto-CRUD: {ex.Message}");
        }
    }

    #region MÉTODOS MANUALES (CRUD & AUTH)

    public async Task<bool> RegisterUserAsync(string email, string password, string username)
    {
        if (!isFirebaseInitialized) return false;
        try
        {
            AuthResult result = await auth.CreateUserWithEmailAndPasswordAsync(email, password);
            currentUserId = result.User.UserId;
            currentEmail = result.User.Email;
            isLoggedIn = true;

            DocumentReference docRef = db.Collection("users").Document(currentUserId);
            Dictionary<string, object> userData = new Dictionary<string, object>
            {
                { "username", username },
                { "email", email },
                { "level", 1 },
                { "score", 0 },
                { "maxHealth", 5 },
                { "createdAt", Timestamp.GetCurrentTimestamp() }
            };
            await docRef.SetAsync(userData);
            return true;
        }
        catch (Exception ex)
        {
            Debug.LogError($"[Firebase Auth] Error: {ex.Message}");
            return false;
        }
    }

    public async Task UpdateUserStatsAsync(int newLevel, int newScore, int newMaxHealth)
    {
        if (!isLoggedIn) return;
        try
        {
            DocumentReference docRef = db.Collection("users").Document(currentUserId);
            Dictionary<string, object> updates = new Dictionary<string, object>
            {
                { "level", newLevel },
                { "score", newScore },
                { "maxHealth", newMaxHealth },
                { "lastUpdated", Timestamp.GetCurrentTimestamp() }
            };
            await docRef.UpdateAsync(updates);
        }
        catch (Exception ex)
        {
            Debug.LogError($"[Firestore] Error: {ex.Message}");
        }
    }

    #endregion
}
