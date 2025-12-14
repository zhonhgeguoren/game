using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using System.Collections;
using System.Collections.Generic;

public class CompleteGameManager : MonoBehaviour
{
    [Header("Player Settings")]
    public GameObject playerPrefab;
    public float moveSpeed = 8f;
    public float rotationSpeed = 120f;
    public float jumpForce = 7f;
    
    [Header("Train Settings")]
    public GameObject trainPrefab;
    public float trainSpeed = 4f;
    
    [Header("UI Elements")]
    public Canvas mainCanvas;
    public GameObject mainMenuPanel;
    public GameObject settingsPanel;
    public GameObject nameInputPanel;
    public GameObject inGameUIPanel;
    public GameObject objectSelectionPanel;
    
    [Header("Buttons")]
    public Button playButton;
    public Button settingsButton;
    public Button exitButton;
    public Button closeSettingsButton;
    public Button closeNameButton;
    public Button submitNameButton;
    public Button backToMenuButton;
    public Button selectCarButton;
    public Button selectTrainButton;
    
    [Header("Input Fields")]
    public InputField nameInputField;
    public Text playerNameDisplay;
    public Text gameStatusText;
    public Text currentObjectText;
    
    [Header("Camera")]
    public Camera mainCamera;
    public Vector3 cameraOffset = new Vector3(0, 3, -5);
    
    private GameObject currentObject;
    private Rigidbody currentRb;
    private string playerName = "Player";
    private bool isGameStarted = false;
    private Vector3 startPosition = new Vector3(0, 1, 0);
    private MovableObject currentMovableObject;
    private List<MovableObject> allObjects = new List<MovableObject>();

    // Базовый класс для всех движущихся объектов
    public abstract class MovableObject
    {
        public GameObject gameObject { get; protected set; }
        public string ObjectName { get; protected set; }
        public bool IsActive { get; protected set; }
        
        public abstract void Initialize(GameObject obj, string name);
        public abstract void Move();
        public abstract void ResetPosition();
        public virtual void SetActive(bool active)
        {
            IsActive = active;
            if (gameObject != null)
                gameObject.SetActive(active);
        }
    }

    // Класс машинки (основной объект)
    public class Car : MovableObject
    {
        private float moveSpeed;
        private float rotationSpeed;
        private float jumpForce;
        private Rigidbody rb;
        
        public Car(float speed, float rotation, float jump)
        {
            moveSpeed = speed;
            rotationSpeed = rotation;
            jumpForce = jump;
        }
        
        public override void Initialize(GameObject obj, string name)
        {
            gameObject = obj;
            ObjectName = name;
            
            // Создаем визуал машинки
            GameObject body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            body.transform.SetParent(gameObject.transform);
            body.transform.localPosition = new Vector3(0, 0.5f, 0);
            body.transform.localScale = new Vector3(1.5f, 0.5f, 3f);
            body.GetComponent<Renderer>().material.color = Color.red;
            
            // Колеса
            CreateWheel(new Vector3(0.75f, 0.25f, 1.2f));
            CreateWheel(new Vector3(-0.75f, 0.25f, 1.2f));
            CreateWheel(new Vector3(0.75f, 0.25f, -1.2f));
            CreateWheel(new Vector3(-0.75f, 0.25f, -1.2f));
            
            rb = gameObject.AddComponent<Rigidbody>();
            rb.mass = 2f;
            rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
            
            gameObject.AddComponent<BoxCollider>();
        }
        
        private void CreateWheel(Vector3 position)
        {
            GameObject wheel = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            wheel.transform.SetParent(gameObject.transform);
            wheel.transform.localPosition = position;
            wheel.transform.localScale = new Vector3(0.4f, 0.1f, 0.4f);
            wheel.transform.Rotate(0, 0, 90);
            wheel.GetComponent<Renderer>().material.color = Color.black;
        }
        
        public override void Move()
        {
            if (!IsActive || rb == null) return;
            
            // Движение WASD
            float moveHorizontal = Input.GetAxis("Horizontal");
            float moveVertical = Input.GetAxis("Vertical");
            
            Vector3 movement = gameObject.transform.forward * moveVertical * moveSpeed;
            rb.AddForce(movement, ForceMode.Acceleration);
            
            // Поворот
            float rotation = moveHorizontal * rotationSpeed * Time.deltaTime;
            gameObject.transform.Rotate(0, rotation, 0);
            
            // Прыжок
            if (Input.GetKeyDown(KeyCode.Space) && IsGrounded())
            {
                rb.AddForce(Vector3.up * jumpForce, ForceMode.Impulse);
            }
            
            // Ограничение максимальной скорости
            if (rb.velocity.magnitude > moveSpeed)
            {
                rb.velocity = rb.velocity.normalized * moveSpeed;
            }
        }
        
        private bool IsGrounded()
        {
            return Physics.Raycast(gameObject.transform.position, Vector3.down, 1.1f);
        }
        
        public override void ResetPosition()
        {
            if (gameObject != null && rb != null)
            {
                gameObject.transform.position = new Vector3(0, 1, 0);
                gameObject.transform.rotation = Quaternion.identity;
                rb.velocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
            }
        }
    }

    // Класс поезда (дочерний объект)
    public class Train : MovableObject
    {
        private float speed;
        private Rigidbody rb;
        private List<GameObject> wagons = new List<GameObject>();
        
        public Train(float trainSpeed)
        {
            speed = trainSpeed;
        }
        
        public override void Initialize(GameObject obj, string name)
        {
            gameObject = obj;
            ObjectName = name;
            
            // Создаем локомотив
            GameObject locomotive = GameObject.CreatePrimitive(PrimitiveType.Cube);
            locomotive.transform.SetParent(gameObject.transform);
            locomotive.transform.localPosition = Vector3.zero;
            locomotive.transform.localScale = new Vector3(2f, 1f, 4f);
            locomotive.GetComponent<Renderer>().material.color = Color.blue;
            
            // Труба
            GameObject chimney = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            chimney.transform.SetParent(gameObject.transform);
            chimney.transform.localPosition = new Vector3(0, 0.75f, -1f);
            chimney.transform.localScale = new Vector3(0.3f, 0.5f, 0.3f);
            chimney.GetComponent<Renderer>().material.color = Color.black;
            
            // Создаем вагоны
            CreateWagon(new Vector3(0, 0, 5f), Color.green);
            CreateWagon(new Vector3(0, 0, 10f), Color.yellow);
            CreateWagon(new Vector3(0, 0, 15f), Color.magenta);
            
            rb = gameObject.AddComponent<Rigidbody>();
            rb.mass = 5f;
            rb.constraints = RigidbodyConstraints.FreezeRotation;
            
            gameObject.AddComponent<BoxCollider>();
        }
        
        private void CreateWagon(Vector3 position, Color color)
        {
            GameObject wagon = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wagon.transform.SetParent(gameObject.transform);
            wagon.transform.localPosition = position;
            wagon.transform.localScale = new Vector3(1.5f, 0.8f, 3f);
            wagon.GetComponent<Renderer>().material.color = color;
            wagons.Add(wagon);
        }
        
        public override void Move()
        {
            if (!IsActive || rb == null) return;
            
            // Поезд движется только вперед/назад по прямой
            float moveInput = Input.GetAxis("Vertical");
            Vector3 movement = gameObject.transform.forward * moveInput * speed;
            
            rb.AddForce(movement, ForceMode.Acceleration);
            
            // Ограничение скорости
            if (rb.velocity.magnitude > speed)
            {
                rb.velocity = rb.velocity.normalized * speed;
            }
        }
        
        public override void ResetPosition()
        {
            if (gameObject != null && rb != null)
            {
                gameObject.transform.position = new Vector3(10, 1, 0);
                gameObject.transform.rotation = Quaternion.identity;
                rb.velocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
            }
        }
    }

    void Start()
    {
        CreateUI();
        SetupCamera();
        CreateObjects();
        SetupEventListeners();
        ShowMainMenu();
    }

    void Update()
    {
        if (isGameStarted && currentMovableObject != null && currentMovableObject.IsActive)
        {
            currentMovableObject.Move();
            UpdateCamera();
        }
        
        HandleEscapeKey();
        HandleObjectSwitch();
    }

    void CreateUI()
    {
        // Создаем Canvas если не назначен
        if (mainCanvas == null)
        {
            GameObject canvasObj = new GameObject("MainCanvas");
            mainCanvas = canvasObj.AddComponent<Canvas>();
            mainCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvasObj.AddComponent<CanvasScaler>();
            canvasObj.AddComponent<GraphicRaycaster>();
        }

        CreatePanels();
    }

    void CreatePanels()
    {
        // Главное меню
        if (mainMenuPanel == null)
        {
            mainMenuPanel = CreatePanel("MainMenuPanel", new Color(0.2f, 0.2f, 0.2f, 0.9f));
            CreateText("Title", "3D ИГРА: МАШИНКА И ПОЕЗД", new Vector2(0, 100), new Vector2(300, 40), mainMenuPanel.transform, 18);
            CreateButton("PlayButton", "НАЧАТЬ ИГРУ", new Vector2(0, 50), new Vector2(160, 30), mainMenuPanel.transform);
            CreateButton("SettingsButton", "НАСТРОЙКИ", new Vector2(0, 0), new Vector2(160, 30), mainMenuPanel.transform);
            CreateButton("ExitButton", "ВЫХОД", new Vector2(0, -50), new Vector2(160, 30), mainMenuPanel.transform);
        }

        // Панель ввода имени
        if (nameInputPanel == null)
        {
            nameInputPanel = CreatePanel("NameInputPanel", new Color(0.3f, 0.3f, 0.4f, 0.95f));
            CreateText("NameTitle", "ВВЕДИТЕ ВАШЕ ИМЯ", new Vector2(0, 60), new Vector2(250, 30), nameInputPanel.transform, 16);
            
            GameObject nameInputObj = new GameObject("NameInputField");
            nameInputObj.transform.SetParent(nameInputPanel.transform);
            nameInputField = nameInputObj.AddComponent<InputField>();
            
            // Placeholder
            GameObject placeholderObj = new GameObject("Placeholder");
            placeholderObj.transform.SetParent(nameInputObj.transform);
            Text placeholderText = placeholderObj.AddComponent<Text>();
            placeholderText.text = "Введите ваше имя";
            placeholderText.color = new Color(0.5f, 0.5f, 0.5f);
            placeholderText.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            placeholderText.fontSize = 14;
            placeholderText.alignment = TextAnchor.MiddleLeft;
            
            // Text
            GameObject textObj = new GameObject("Text");
            textObj.transform.SetParent(nameInputObj.transform);
            Text inputText = textObj.AddComponent<Text>();
            inputText.color = Color.white;
            inputText.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            inputText.fontSize = 14;
            inputText.alignment = TextAnchor.MiddleLeft;
            
            RectTransform inputRt = nameInputObj.GetComponent<RectTransform>();
            inputRt.sizeDelta = new Vector2(200, 30);
            inputRt.anchoredPosition = new Vector2(0, 20);
            
            nameInputField.placeholder = placeholderText;
            nameInputField.textComponent = inputText;
            
            CreateButton("SubmitNameButton", "ПРИНЯТЬ", new Vector2(0, -30), new Vector2(120, 25), nameInputPanel.transform);
            CreateButton("CloseNameButton", "×", new Vector2(95, 95), new Vector2(25, 25), nameInputPanel.transform);
        }

        // Панель выбора объекта
        if (objectSelectionPanel == null)
        {
            objectSelectionPanel = CreatePanel("ObjectSelectionPanel", new Color(0.3f, 0.4f, 0.3f, 0.95f));
            CreateText("SelectionTitle", "ВЫБЕРИТЕ ОБЪЕКТ ДЛЯ УПРАВЛЕНИЯ", new Vector2(0, 60), new Vector2(280, 30), objectSelectionPanel.transform, 16);
            CreateButton("SelectCarButton", "🚗 МАШИНКА", new Vector2(0, 20), new Vector2(180, 30), objectSelectionPanel.transform);
            CreateButton("SelectTrainButton", "🚂 ПОЕЗД", new Vector2(0, -20), new Vector2(180, 30), objectSelectionPanel.transform);
        }

        // Панель настроек
        if (settingsPanel == null)
        {
            settingsPanel = CreatePanel("SettingsPanel", new Color(0.4f, 0.3f, 0.3f, 0.95f));
            CreateText("SettingsTitle", "НАСТРОЙКИ", new Vector2(0, 80), new Vector2(200, 30), settingsPanel.transform, 20);
            CreateButton("CloseSettingsButton", "×", new Vector2(95, 95), new Vector2(25, 25), settingsPanel.transform);
        }

        // Игровой UI
        if (inGameUIPanel == null)
        {
            inGameUIPanel = CreatePanel("InGameUI", new Color(0, 0, 0, 0.3f));
            
            // Имя игрока
            GameObject nameDisplayObj = new GameObject("PlayerNameDisplay");
            nameDisplayObj.transform.SetParent(inGameUIPanel.transform);
            playerNameDisplay = nameDisplayObj.AddComponent<Text>();
            playerNameDisplay.color = Color.white;
            playerNameDisplay.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            playerNameDisplay.fontSize = 16;
            playerNameDisplay.alignment = TextAnchor.UpperLeft;
            
            RectTransform nameRt = nameDisplayObj.GetComponent<RectTransform>();
            nameRt.anchoredPosition = new Vector2(-180, 90);
            nameRt.sizeDelta = new Vector2(200, 30);
            
            // Статус игры
            GameObject statusObj = new GameObject("GameStatus");
            statusObj.transform.SetParent(inGameUIPanel.transform);
            gameStatusText = statusObj.AddComponent<Text>();
            gameStatusText.color = Color.yellow;
            gameStatusText.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            gameStatusText.fontSize = 14;
            gameStatusText.alignment = TextAnchor.UpperCenter;
            
            RectTransform statusRt = statusObj.GetComponent<RectTransform>();
            statusRt.anchoredPosition = new Vector2(0, 90);
            statusRt.sizeDelta = new Vector2(300, 30);
            
            // Текущий объект
            GameObject currentObj = new GameObject("CurrentObjectText");
            currentObj.transform.SetParent(inGameUIPanel.transform);
            currentObjectText = currentObj.AddComponent<Text>();
            currentObjectText.color = Color.cyan;
            currentObjectText.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            currentObjectText.fontSize = 14;
            currentObjectText.alignment = TextAnchor.UpperRight;
            
            RectTransform currentRt = currentObj.GetComponent<RectTransform>();
            currentRt.anchoredPosition = new Vector2(180, 60);
            currentRt.sizeDelta = new Vector2(200, 30);
            
            CreateButton("BackToMenuButton", "В МЕНЮ", new Vector2(180, 90), new Vector2(100, 25), inGameUIPanel.transform);
        }
    }

    GameObject CreatePanel(string name, Color color)
    {
        GameObject panel = new GameObject(name);
        panel.transform.SetParent(mainCanvas.transform);
        
        Image image = panel.AddComponent<Image>();
        image.color = color;
        
        RectTransform rt = panel.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(300, 200);
        rt.anchoredPosition = Vector2.zero;
        
        return panel;
    }

    Button CreateButton(string name, string text, Vector2 position, Vector2 size, Transform parent)
    {
        GameObject buttonObj = new GameObject(name);
        buttonObj.transform.SetParent(parent);
        
        Button button = buttonObj.AddComponent<Button>();
        Image buttonImage = buttonObj.AddComponent<Image>();
        buttonImage.color = new Color(0.3f, 0.3f, 0.5f);
        
        GameObject textObj = new GameObject("Text");
        textObj.transform.SetParent(buttonObj.transform);
        Text buttonText = textObj.AddComponent<Text>();
        buttonText.text = text;
        buttonText.color = Color.white;
        buttonText.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        buttonText.fontSize = 14;
        buttonText.alignment = TextAnchor.MiddleCenter;
        
        RectTransform buttonRt = buttonObj.GetComponent<RectTransform>();
        buttonRt.sizeDelta = size;
        buttonRt.anchoredPosition = position;
        
        RectTransform textRt = textObj.GetComponent<RectTransform>();
        textRt.anchorMin = Vector2.zero;
        textRt.anchorMax = Vector2.one;
        textRt.sizeDelta = Vector2.zero;
        textRt.anchoredPosition = Vector2.zero;
        
        return button;
    }

    void CreateText(string name, string text, Vector2 position, Vector2 size, Transform parent, int fontSize = 14)
    {
        GameObject textObj = new GameObject(name);
        textObj.transform.SetParent(parent);
        
        Text textComp = textObj.AddComponent<Text>();
        textComp.text = text;
        textComp.color = Color.white;
        textComp.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        textComp.fontSize = fontSize;
        textComp.alignment = TextAnchor.MiddleCenter;
        
        RectTransform rt = textObj.GetComponent<RectTransform>();
        rt.sizeDelta = size;
        rt.anchoredPosition = position;
    }

    void SetupEventListeners()
    {
        FindAndSetupButtons();
        
        playButton.onClick.AddListener(ShowNameInput);
        settingsButton.onClick.AddListener(ShowSettings);
        exitButton.onClick.AddListener(ExitGame);
        closeSettingsButton.onClick.AddListener(HideSettings);
        closeNameButton.onClick.AddListener(ShowMainMenu);
        submitNameButton.onClick.AddListener(ShowObjectSelection);
        backToMenuButton.onClick.AddListener(BackToMainMenu);
        selectCarButton.onClick.AddListener(() => SelectObject(0));
        selectTrainButton.onClick.AddListener(() => SelectObject(1));
    }

    void FindAndSetupButtons()
    {
        if (playButton == null) playButton = GameObject.Find("PlayButton").GetComponent<Button>();
        if (settingsButton == null) settingsButton = GameObject.Find("SettingsButton").GetComponent<Button>();
        if (exitButton == null) exitButton = GameObject.Find("ExitButton").GetComponent<Button>();
        if (closeSettingsButton == null) closeSettingsButton = GameObject.Find("CloseSettingsButton").GetComponent<Button>();
        if (closeNameButton == null) closeNameButton = GameObject.Find("CloseNameButton").GetComponent<Button>();
        if (submitNameButton == null) submitNameButton = GameObject.Find("SubmitNameButton").GetComponent<Button>();
        if (backToMenuButton == null) backToMenuButton = GameObject.Find("BackToMenuButton").GetComponent<Button>();
        if (selectCarButton == null) selectCarButton = GameObject.Find("SelectCarButton").GetComponent<Button>();
        if (selectTrainButton == null) selectTrainButton = GameObject.Find("SelectTrainButton").GetComponent<Button>();
    }

    void CreateObjects()
    {
        // Создаем машинку
        GameObject carObj = new GameObject("Car");
        Car car = new Car(moveSpeed, rotationSpeed, jumpForce);
        car.Initialize(carObj, "Машинка");
        car.ResetPosition();
        car.SetActive(false);
        allObjects.Add(car);

        // Создаем поезд
        GameObject trainObj = new GameObject("Train");
        Train train = new Train(trainSpeed);
        train.Initialize(trainObj, "Поезд");
        train.ResetPosition();
        train.SetActive(false);
        allObjects.Add(train);
    }

    void SetupCamera()
    {
        if (mainCamera == null)
            mainCamera = Camera.main;
        
        if (mainCamera == null)
        {
            GameObject cameraObj = new GameObject("MainCamera");
            mainCamera = cameraObj.AddComponent<Camera>();
            cameraObj.AddComponent<AudioListener>();
            mainCamera.tag = "MainCamera";
        }
    }

    void UpdateCamera()
    {
        if (currentMovableObject != null && currentMovableObject.gameObject != null && mainCamera != null)
        {
            Vector3 targetPosition = currentMovableObject.gameObject.transform.position + cameraOffset;
            mainCamera.transform.position = Vector3.Lerp(mainCamera.transform.position, targetPosition, Time.deltaTime * 5f);
            mainCamera.transform.LookAt(currentMovableObject.gameObject.transform.position + Vector3.up);
        }
    }

    void HandleEscapeKey()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (settingsPanel.activeSelf)
                HideSettings();
            else if (nameInputPanel.activeSelf)
                ShowMainMenu();
            else if (objectSelectionPanel.activeSelf)
                ShowNameInput();
            else if (isGameStarted)
                BackToMainMenu();
        }
    }

    void HandleObjectSwitch()
    {
        if (isGameStarted && Input.GetKeyDown(KeyCode.Tab))
        {
            SwitchToNextObject();
        }
    }

    void SwitchToNextObject()
    {
        if (allObjects.Count == 0) return;
        
        int currentIndex = allObjects.IndexOf(currentMovableObject);
        int nextIndex = (currentIndex + 1) % allObjects.Count;
        
        SelectObject(nextIndex);
    }

    public void ShowMainMenu()
    {
        mainMenuPanel.SetActive(true);
        settingsPanel.SetActive(false);
        nameInputPanel.SetActive(false);
        objectSelectionPanel.SetActive(false);
        inGameUIPanel.SetActive(false);
        
        foreach (var obj in allObjects)
        {
            obj.SetActive(false);
        }
        
        isGameStarted = false;
        gameStatusText.text = "";
    }

    public void ShowNameInput()
    {
        mainMenuPanel.SetActive(false);
        nameInputPanel.SetActive(true);
        nameInputField.text = playerName;
    }

    public void ShowObjectSelection()
    {
        playerName = string.IsNullOrEmpty(nameInputField.text) ? "Player" : nameInputField.text;
        nameInputPanel.SetActive(false);
        objectSelectionPanel.SetActive(true);
    }

    public void ShowSettings()
    {
        mainMenuPanel.SetActive(false);
        settingsPanel.SetActive(true);
    }

    public void HideSettings()
    {
        settingsPanel.SetActive(false);
        mainMenuPanel.SetActive(true);
    }

    public void SelectObject(int objectIndex)
    {
        if (objectIndex < 0 || objectIndex >= allObjects.Count) return;
        
        // Деактивируем все объекты
        foreach (var obj in allObjects)
        {
            obj.SetActive(false);
        }
        
        // Активируем выбранный объект
        currentMovableObject = allObjects[objectIndex];
        currentMovableObject.SetActive(true);
        currentMovableObject.ResetPosition();
        
        // Настраиваем UI
        objectSelectionPanel.SetActive(false);
        inGameUIPanel.SetActive(true);
        
        playerNameDisplay.text = $"Игрок: {playerName}";
        currentObjectText.text = $"Объект: {currentMovableObject.ObjectName}";
        
        isGameStarted = true;
        
        string controls = currentMovableObject is Car ? 
            "WASD - движение, МЫШЬ - поворот, ПРОБЕЛ - прыжок" : 
            "W/S - движение вперед/назад";
            
        gameStatusText.text = $"Управление: {controls}. TAB - сменить объект";
        
        StartCoroutine(ClearStatusTextAfterDelay(5f));
    }

    public void BackToMainMenu()
    {
        ShowMainMenu();
    }

    public void ExitGame()
    {
        Debug.Log("Выход из игры");
        Application.Quit();
        
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }

    IEnumerator ClearStatusTextAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);
        gameStatusText.text = "";
    }
}