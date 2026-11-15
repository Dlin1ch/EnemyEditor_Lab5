using Clicker;
using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls; // Для Ellipse
using System.Windows.Input;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace EnemyEditor
{
    public partial class GameWindow : Window
    {
        // ==================== ПОЛЯ ====================
        private EnemyStorage storage;
        private Player player;
        private IEnemy? currentEnemy;
        private string iconsFolder;

        // Таймер и сферы
        private DispatcherTimer? gameTimer;
        private List<CCollectable> activeSpheres;
        private double spawnTimer = 0;
        private Random rng = new Random();

        // Сохранение игрока
        private string saveFilePath;
        private ISaveList<Player> playerSaver;

        // ==================== СОБЫТИЯ ====================

        // Делегаты и события для сфер
        public delegate void SphereEventHandler(object sender, SphereEventArgs e);
        public event SphereEventHandler? AddSphereEvent;    // Добавление сферы на сцену
        public event SphereEventHandler? RemoveSphereEvent; // Удаление сферы со сцены

        // Делегат и событие для появления/замены врага
        public delegate void EnemySpawnEventHandler(object sender, EnemySpawnEventArgs e);
        public event EnemySpawnEventHandler? EnemySpawned;

        // ==================== КОНСТРУКТОР ====================
        public GameWindow()
        {
            InitializeComponent();
            storage = new EnemyStorage();
            player = new Player();
            activeSpheres = new List<CCollectable>();

            string desktopPath = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
            iconsFolder = System.IO.Path.Combine(desktopPath, "ClickerData", "Icons");
            saveFilePath = System.IO.Path.Combine(desktopPath, "ClickerData", "player_save.json");

            playerSaver = new JsonPlayerSaver();

            // ПОДПИСКА НА СОБЫТИЯ (все обработчики подключаются в одном месте)
            AddSphereEvent += AddSphereToScene;
            RemoveSphereEvent += RemoveSphereFromScene;
            RemoveSphereEvent += LogSphereMessage;
            EnemySpawned += OnEnemySpawned;

            try
            {
                storage.LoadFromDefaultPath();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                Close();
                return;
            }

            SpawnNextEnemy(); // Создаем первого врага
            UpdateUI();       // Обновляем интерфейс

            // Запускаем игровой таймер (30 FPS)
            gameTimer = new DispatcherTimer();
            gameTimer.Interval = new TimeSpan(0, 0, 0, 0, 33);
            gameTimer.Tick += GameTimer_Tick;
            gameTimer.Start();
        }

        private void Window_Closed(object sender, EventArgs e)
        {
            gameTimer?.Stop();
        }

        // ==================== ИГРОВОЙ ЦИКЛ ====================
        private void GameTimer_Tick(object? sender, EventArgs e)
        {
            double delta = 0.033; // Прошло секунд

            player.Update(delta); // Обновляем перезарядку и баффы

            // Индикатор перезарядки
            if (player.CanClick()) CooldownBar.Value = 1;
            else CooldownBar.Value = 0;

            UpdateSpheres(delta); // Логика сфер
            UpdateUI();           // Обновление текста (здоровье, золото и т.д.)
        }

        // ==================== ЛОГИКА СФЕР ====================

        private void UpdateSpheres(double delta)
        {
            // Удаление просроченных сфер
            for (int i = activeSpheres.Count - 1; i >= 0; i--)
            {
                if (activeSpheres[i].updateLifetime(delta))
                {
                    // ВЫЗЫВАЕМ СОБЫТИЕ УДАЛЕНИЯ (окно само уберет сферу с холста)
                    SphereEventArgs e = new SphereEventArgs(activeSpheres[i].getSprite());
                    e.msg = "Сфера исчезла!";
                    RemoveSphereEvent?.Invoke(this, e);

                    activeSpheres.RemoveAt(i);
                }
            }

            // Создание новых сфер
            spawnTimer += delta;
            if (spawnTimer >= 3.0)
            {
                spawnTimer = 0;
                SpawnSphere();
            }
        }

        private void SpawnSphere()
        {
            // Случайная позиция в пределах сцены
            double x = rng.NextDouble() * (GameScene.ActualWidth - 40) + 20;
            double y = rng.NextDouble() * (GameScene.ActualHeight - 40) + 20;
            double size = 30;
            double lifetime = 3.0;

            // Создаем сферу (50% на золото, 50% на урон)
            CCollectable sphere;
            if (rng.NextDouble() < 0.5)
                sphere = new CGoldGiver(new Point(x, y), size, lifetime, player.Lvl);
            else
                sphere = new CDamageBooster(new Point(x, y), size, lifetime);

            activeSpheres.Add(sphere);

            // ВЫЗЫВАЕМ СОБЫТИЕ ДОБАВЛЕНИЯ
            AddSphereEvent?.Invoke(this, new SphereEventArgs(sphere.getSprite()));
        }

        private void GameScene_MouseDown(object sender, MouseButtonEventArgs e)
        {
            Point mousePos = e.GetPosition(GameScene);

            // Проверяем, попали ли в какую-нибудь сферу
            for (int i = activeSpheres.Count - 1; i >= 0; i--)
            {
                if (activeSpheres[i].onClick(player, mousePos))
                {
                    // ВЫЗЫВАЕМ СОБЫТИЕ УДАЛЕНИЯ ПРИ КЛИКЕ
                    SphereEventArgs args = new SphereEventArgs(activeSpheres[i].getSprite());
                    args.msg = "Сфера собрана!";
                    RemoveSphereEvent?.Invoke(this, args);

                    activeSpheres.RemoveAt(i);
                    return;
                }
            }
        }

        // ==================== ПРОТИВНИК ====================

        private void SpawnNextEnemy()
        {
            CEnemyTemplate? template = storage.GetRandomTemplate();
            if (template == null)
            {
                MessageBox.Show("Нет шаблонов противников!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                Close();
                return;
            }

            currentEnemy = storage.CreateEnemy(template, player.Lvl);

            // ПОДПИСКА НА СОБЫТИЕ УРОНА (чтобы UI обновлялся при получении урона)
            if (currentEnemy is CEnemy cEnemy)
            {
                cEnemy.OnDamaged += Enemy_OnDamaged;
            }

            UpdateEnemyIcon(); // Загружаем иконку
        }

        private void EnemyButton_Click(object sender, RoutedEventArgs e)
        {
            if (currentEnemy == null) return;
            if (!player.CanClick()) return; // Проверка перезарядки

            BigNumber damage = player.DealDamage();
            currentEnemy.TakeDamage(damage); // Наносим урон (событие урона сработает автоматически)

            player.ResetClick(); // Сбрасываем перезарядку

            // Если враг убит
            if (currentEnemy.IsDead())
            {
                player.AddGold(currentEnemy.Gold); // Начисляем золото

                // ВЫЗЫВАЕМ СОБЫТИЕ ПОЯВЛЕНИЯ НОВОГО ВРАГА
                CEnemyTemplate? template = storage.GetRandomTemplate();
                if (template != null)
                {
                    IEnemy newEnemy = storage.CreateEnemy(template, player.Lvl);
                    EnemySpawned?.Invoke(this, new EnemySpawnEventArgs(newEnemy));
                }
            }
            UpdateUI();
        }

        private void UpdateEnemyIcon()
        {
            if (currentEnemy == null) return;

            string iconPath = System.IO.Path.Combine(iconsFolder, currentEnemy.IconName);
            if (!System.IO.File.Exists(iconPath))
                iconPath = System.IO.Path.Combine(iconsFolder, "Monsters", currentEnemy.IconName);

            if (System.IO.File.Exists(iconPath))
            {
                BitmapImage bitmap = new BitmapImage();
                bitmap.BeginInit();
                bitmap.CacheOption = BitmapCacheOption.OnLoad;
                bitmap.UriSource = new Uri(iconPath);
                bitmap.EndInit();
                EnemyImage.Source = bitmap;
            }
            else
            {
                EnemyImage.Source = null;
            }
        }

        // ==================== ОБНОВЛЕНИЕ UI ====================

        private void UpdateUI()
        {
            if (currentEnemy == null) return;

            EnemyNameText.Text = currentEnemy.Name;
            EnemyHPText.Text = currentEnemy.CurrentLife.ToString();
            EnemyGoldText.Text = currentEnemy.Gold.ToString();

            LevelText.Text = player.Lvl.ToString();
            GoldText.Text = player.Gold.ToString();
            DamageText.Text = player.Damage.ToString();
            UpgradeCostText.Text = player.UpgradeCost.ToString();
            UpgradeCooldownCostText.Text = player.UpgradeCooldownCost.ToString();
        }

        private void UpgradeButton_Click(object sender, RoutedEventArgs e)
        {
            if (player.TryUpgrade()) { }
            else { MessageBox.Show("Не хватает золота!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning); }
            UpdateUI();
        }

        private void UpgradeCooldownButton_Click(object sender, RoutedEventArgs e)
        {
            if (player.TryUpgradeCooldown()) { }
            else { MessageBox.Show("Не хватает золота!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning); }
            UpdateUI();
        }

        // ==================== СОХРАНЕНИЕ ====================

        private void SaveGameButton_Click(object sender, RoutedEventArgs e)
        {
            playerSaver.Save(player, saveFilePath);
            MessageBox.Show("Игра сохранена!", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void LoadGameButton_Click(object sender, RoutedEventArgs e)
        {
            if (System.IO.File.Exists(saveFilePath))
            {
                player = playerSaver.Load(saveFilePath);
                UpdateUI();
                MessageBox.Show("Игра загружена!", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            else
            {
                MessageBox.Show("Файл сохранения не найден!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        // ==================== ОБРАБОТЧИКИ СОБЫТИЙ ====================

        // Урон противнику (обновляет полоску здоровья)
        private void Enemy_OnDamaged(object sender, EnemyEventArgs e)
        {
            UpdateUI();
        }

        // Добавление сферы на сцену
        private void AddSphereToScene(object sender, SphereEventArgs e)
        {
            GameScene.Children.Add(e.sprite);
        }

        // Удаление сферы со сцены
        private void RemoveSphereFromScene(object sender, SphereEventArgs e)
        {
            GameScene.Children.Remove(e.sprite);
        }

        // Добавление сообщения в лог
        private void LogSphereMessage(object sender, SphereEventArgs e)
        {
            LogListBox.Items.Insert(0, e.msg);
            while (LogListBox.Items.Count > 20)
            {
                LogListBox.Items.RemoveAt(20);
            }
        }

        // Обработчик появления нового врага (через событие)
        private void OnEnemySpawned(object sender, EnemySpawnEventArgs e)
        {
            currentEnemy = e.NewEnemy;

            // Подписываемся на урон нового врага
            if (currentEnemy is CEnemy cEnemy)
            {
                cEnemy.OnDamaged += Enemy_OnDamaged;
            }

            UpdateEnemyIcon();
            UpdateUI();
        }
    }
}