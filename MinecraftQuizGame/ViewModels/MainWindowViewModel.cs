using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.Input;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;

namespace MinecraftQuizGame.ViewModels
{
    public class AnswerOption
    {
        public string Text { get; set; } = string.Empty;
        public bool IsCorrect { get; set; }
        public string Explanation { get; set; } = string.Empty;
    }

    public class QuizQuestion
    {
        public string QuestionText { get; set; } = string.Empty;
        public string? ImagePath { get; set; }
        public List<AnswerOption> Answers { get; set; } = new();
        public bool ShowExplanationOnSuccess { get; set; }
    }

    public class MainWindowViewModel : INotifyPropertyChanged
    {
        private List<QuizQuestion> _questions = new();
        private int _currentQuestionIndex = 0;
        private int _totalErrors = 0;
        private int _distortionLevel = 0;
        private DispatcherTimer _idleTimer;
        private List<int> _selectedIndicesForQ4 = new();

        private string _currentQuestionText = string.Empty;
        private string _explanationText = string.Empty;
        private IBrush _explanationColor = Brushes.Red;
        private bool _isExplanationVisible = false;
        private bool _isCheckButtonVisible = false;
        private bool _isNextButtonVisible = false;
        private bool _isFinalScreenVisible = false;
        private Bitmap? _currentQuestionImage;
        private IBrush[] _buttonColors = new IBrush[6];



        public MainWindowViewModel()
        {
            LoadQuizData();

            _idleTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(15) };
            _idleTimer.Tick += (s, e) => {
                if (_distortionLevel > 0)
                {
                    _distortionLevel--;
                    OnPropertyChanged(nameof(VisualBlurRadius));
                }
            };
            _idleTimer.Start();

            AnswerCommand = new RelayCommand(OnAnswerClicked);
            CheckQuestion4Command = new RelayCommand(_ => VerifyQuestion4());
            NextQuestionCommand = new RelayCommand(_ => SwitchToNextQuestion());
            RestartGameCommand = new RelayCommand(_ => ResetGame());

            DisplayQuestion();
        }

        private void LoadQuizData()
        {
            _questions.Add(new QuizQuestion
            {
                QuestionText = "Вопрос 1: Как называется эта часть Бастиона?",
                ImagePath = "avares://MinecraftQuizGame/Assets/bastion.png",
                Answers = new List<AnswerOption> {
                    new() { Text = "А) Сокровищница (Treasure)", IsCorrect = false, Explanation = "Пояснение: Центральная часть с лавой и кубами магмы" },
                    new() { Text = "Б) Стойла хоглинов (Hoglin Stables)", IsCorrect = false, Explanation = "Пояснение: Дворы с багровым грибком" },
                    new() { Text = "В) Рампарт (Rampart)", IsCorrect = true },
                    new() { Text = "Г) Жилые комнаты (Residential)", IsCorrect = false, Explanation = "Пояснение: Казармы пиглинов с кусками чернокамня" },
                    new() { Text = "Д) Central Bridge", IsCorrect = false, Explanation = "Пояснение: Длинный разрушенный пролет на входе" },
                    new() { Text = "Е) Башня (Tower)", IsCorrect = false, Explanation = "Пояснение: Высокая вертикальная часть постройки" }
                }
            });

            _questions.Add(new QuizQuestion
            {
                QuestionText = "Вопрос 2: Можно ли вычислить точные координаты Стронгхолда, совершив всего один бросок одного глаза Эндера?",
                Answers = new List<AnswerOption> {
                    new() { Text = "А) Нет, вектор двухмерный", IsCorrect = false, Explanation = "Пояснение: В обычных условиях это так, но здесь работает знание радиуса колец генерации крепостей" },
                    new() { Text = "Б) Да", IsCorrect = true },
                    new() { Text = "В) Да, но до 1.15", IsCorrect = false, Explanation = "Пояснение: Случайное смещение в 1.16 — это миф, траектория глаза осталась идеально точной" },
                    new() { Text = "Г) Да, если Y=64", IsCorrect = false, Explanation = "Пояснение: Высота игрока не влияет на горизонтальный вектор направления глаза, калькуляторы считывают на любой высоте" },
                    new() { Text = "Д) Да, но до 1.12", IsCorrect = false, Explanation = "Пояснение: Красивый технический миф, стронгхолды всегда генерировались по круговым кольцам" },
                    new() { Text = "Е) Нет, только на 1 кольцо", IsCorrect = false, Explanation = "Пояснение: Глаз всегда летит к ближайшей крепости, в каком бы кольце она ни находилась" }
                }
            });

            _questions.Add(new QuizQuestion
            {
                QuestionText = "Вопрос 3: Какой размер имеет один технологический квадрант в Незере (аду), используемый игрой для генерации Бастионов и Крепостей?",
                Answers = new List<AnswerOption> {
                    new() { Text = "А) 128 х 128 блоков", IsCorrect = false, Explanation = "Пояснение: Ошибочная логика: чанк имеет размер 16х16 блоков, а 128 блоков — это лишь радиус прогрузки" },
                    new() { Text = "Б) 256 х 256 блоков", IsCorrect = false, Explanation = "Пояснение: В 1.16 высоту ада не меняли в плане квадрантов, а 256 — это максимальная высота мира" },
                    new() { Text = "В) 1024 х 1024 блоков", IsCorrect = false, Explanation = "Пояснение: Файл региона .mca действительно хранит 32х32 чанка, что равно 512х512 блоков, а не 1024" },
                    new() { Text = "Г) 512 х 512 блоков", IsCorrect = true },
                    new() { Text = "Д) 64 х 64 блока", IsCorrect = false, Explanation = "Пояснение: Слишком маленький размер, структуры просто не поместились бы в один квадрант" },
                    new() { Text = "Е) 2048 х 2048 блоков", IsCorrect = false, Explanation = "Пояснение: Выдуманный факт, у ада и обычного мира одинаковые границы в 30 миллионов блоков" }
                }
            });
            _questions.Add(new QuizQuestion
            {
                QuestionText = "Вопрос 4: Перед вами шесть названий типов Бастиона. Какие ДВА названия являются официальными типами генерации целых бастионов в коде Minecraft?",
                Answers = new List<AnswerOption> {
                    new() { Text = "1) Lava Housing", IsCorrect = false, Explanation = "Пояснение: Сленг спидраннеров" },
                    new() { Text = "2) Bridge", IsCorrect = true },
                    new() { Text = "3) Housing Stairs", IsCorrect = false, Explanation = "Пояснение: Это лишь название папки с элементами лестниц внутри файлов игры" },
                    new() { Text = "4) Classic Housing", IsCorrect = false, Explanation = "Пояснение: Сленг спидраннеров" },
                    new() { Text = "5) Hoglin Stables", IsCorrect = true },
                    new() { Text = "6) Treasure Units", IsCorrect = false, Explanation = "Пояснение: Гибрид из реальных названий папок treasure и units, но такого типа бастиона нет" }
                }
            });

            _questions.Add(new QuizQuestion
            {
                QuestionText = "Вопрос 5: Какая версия Minecraft является общепринятым стандартом и лучшим выбором для спидрана?",
                ShowExplanationOnSuccess = true,
                Answers = new List<AnswerOption> {
                    new() { Text = "А) 1.16.0", IsCorrect = false },
                    new() { Text = "Б) 1.16.2", IsCorrect = false },
                    new() { Text = "В) 1.16.5", IsCorrect = false },
                    new() { Text = "Г) 1.14.4", IsCorrect = false },
                    new() { Text = "Д) 1.18.2", IsCorrect = false },
                    new() { Text = "Е) 1.16.1", IsCorrect = true, Explanation = "Речь идет о главной категории Any% RSG" }
                }
            });

            _questions.Add(new QuizQuestion
            {
                QuestionText = "Вопрос 6: Какое название носит самый сложный паркурный прыжок в длину на одной высоте, официально пройденный человеком без использования багов?",
                ShowExplanationOnSuccess = true,
                Answers = new List<AnswerOption> {
                    new() { Text = "А) 4-Block Neo", IsCorrect = false },
                    new() { Text = "Б) Triple Headhitter", IsCorrect = false },
                    new() { Text = "В) 2x2 Nix", IsCorrect = true, Explanation = "этот прыжок прошли всего пару человек, и это безумный д11+" },
                    new() { Text = "Г) Double 5B Neo", IsCorrect = false },
                    new() { Text = "Д) Cocoa Bean Quad", IsCorrect = false },
                    new() { Text = "Е) Slime Momentum Jump", IsCorrect = false }
                }
            });

            _questions.Add(new QuizQuestion
            {
                QuestionText = "Вопрос 7: Крепости (Strongholds) генерируются строго по кольцам вокруг спауна. Сколько всего таких колец в игре?",
                Answers = new List<AnswerOption> {
                    new() { Text = "А) 4 кольца", IsCorrect = false },
                    new() { Text = "Б) 12 колец", IsCorrect = false },
                    new() { Text = "В) 16 колец", IsCorrect = false },
                    new() { Text = "Г) 5 кольца", IsCorrect = false },
                    new() { Text = "Д) 8 колец", IsCorrect = true },
                    new() { Text = "Е) 10 колец", IsCorrect = false }
                }
            });

            _questions.Add(new QuizQuestion
            {
                QuestionText = "Вопрос 8: Какое крупное обновление (номер версии) было полностью пропущено в Minecraft Bedrock Edition для синхронизации нумерации с Java?",
                Answers = new List<AnswerOption> {
                    new() { Text = "А) 1.15", IsCorrect = true },
                    new() { Text = "Б) 1.13", IsCorrect = false },
                    new() { Text = "В) 1.14", IsCorrect = false },
                    new() { Text = "Г) 1.12", IsCorrect = false },
                    new() { Text = "Д) 1.10", IsCorrect = false },
                    new() { Text = "Е) 1.17", IsCorrect = false }
                }
            });
        }
        private void DisplayQuestion()
        {
            ResetTimer();
            IsExplanationVisible = false;
            IsNextButtonVisible = false;
            IsCheckButtonVisible = (_currentQuestionIndex == 3);
            _selectedIndicesForQ4.Clear();

            for (int i = 0; i < 6; i++) _buttonColors[i] = SolidColorBrush.Parse("#555555");
            RefreshButtons();

            var q = _questions[_currentQuestionIndex];
            CurrentQuestionText = q.QuestionText;

            if (!string.IsNullOrEmpty(q.ImagePath))
            {
                try
                {
                    CurrentQuestionImage = new Bitmap(AssetLoader.Open(new Uri(q.ImagePath)));
                    HasImage = true;
                }
                catch { HasImage = false; }
            }
            else { HasImage = false; }

            OnPropertyChanged(nameof(Answer0Text)); OnPropertyChanged(nameof(Answer1Text));
            OnPropertyChanged(nameof(Answer2Text)); OnPropertyChanged(nameof(Answer3Text));
            OnPropertyChanged(nameof(Answer4Text)); OnPropertyChanged(nameof(Answer5Text));
        }

        private void OnAnswerClicked(object? param)
        {
            ResetTimer();
            int idx = Convert.ToInt32(param);
            var q = _questions[_currentQuestionIndex];

            if (_currentQuestionIndex == 3)
            {
                if (_selectedIndicesForQ4.Contains(idx))
                {
                    _selectedIndicesForQ4.Remove(idx);
                    _buttonColors[idx] = SolidColorBrush.Parse("#555555");
                }
                else if (_selectedIndicesForQ4.Count < 2)
                {
                    _selectedIndicesForQ4.Add(idx);
                    _buttonColors[idx] = SolidColorBrush.Parse("#333333");
                }
                RefreshButtons();
                return;
            }

            var option = q.Answers[idx];
            if (option.IsCorrect)
            {
                if (q.ShowExplanationOnSuccess)
                {
                    ExplanationColor = Brushes.Green;
                    ExplanationText = option.Explanation;
                    IsExplanationVisible = true;
                    IsNextButtonVisible = true;
                }
                else
                {
                    SwitchToNextQuestion();
                }
            }
            else
            {
                ApplyPenalty(option.Explanation);
            }
        }

        private void VerifyQuestion4()
        {
            ResetTimer();
            if (_selectedIndicesForQ4.Count != 2) return;

            var q = _questions[_currentQuestionIndex];
            bool success = true;
            string errorsText = "";

            foreach (var idx in _selectedIndicesForQ4)
            {
                if (!q.Answers[idx].IsCorrect)
                {
                    success = false;
                    errorsText += q.Answers[idx].Explanation + "\n";
                }
            }

            if (success)
            {
                SwitchToNextQuestion();
            }
            else
            {
                ApplyPenalty(errorsText.TrimEnd());
            }
        }

        private void ApplyPenalty(string msg)
        {
            _totalErrors++;
            _distortionLevel = Math.Min(5, _distortionLevel + 1);
            OnPropertyChanged(nameof(VisualBlurRadius));

            if (!string.IsNullOrEmpty(msg))
            {
                ExplanationColor = Brushes.Red;
                ExplanationText = msg;
                IsExplanationVisible = true;
            }
        }

        private void SwitchToNextQuestion()
        {
            _distortionLevel = 0;
            OnPropertyChanged(nameof(VisualBlurRadius));
            _currentQuestionIndex++;

            if (_currentQuestionIndex >= _questions.Count)
            {
                IsFinalScreenVisible = true;
                OnPropertyChanged(nameof(TotalErrorsText));
            }
            else
            {
                DisplayQuestion();
            }
        }

        private void ResetTimer() { _idleTimer.Stop(); _idleTimer.Start(); }

        private void RefreshButtons()
        {
            OnPropertyChanged(nameof(Answer0Color)); OnPropertyChanged(nameof(Answer1Color));
            OnPropertyChanged(nameof(Answer2Color)); OnPropertyChanged(nameof(Answer3Color));
            OnPropertyChanged(nameof(Answer4Color)); OnPropertyChanged(nameof(Answer5Color));
        }

        private void ResetGame()
        {
            _currentQuestionIndex = 0;
            _totalErrors = 0;
            _distortionLevel = 0;
            IsFinalScreenVisible = false;
            DisplayQuestion();
        }
        #region MVVM Properties
        public double VisualBlurRadius => _distortionLevel * 2.5;
        public string CurrentQuestionText { get => _currentQuestionText; set { _currentQuestionText = value; OnPropertyChanged(); } }
        public Bitmap? CurrentQuestionImage { get => _currentQuestionImage; set { _currentQuestionImage = value; OnPropertyChanged(); } }
        private bool _hasImage; public bool HasImage { get => _hasImage; set { _hasImage = value; OnPropertyChanged(); } }
        public string ExplanationText { get => _explanationText; set { _explanationText = value; OnPropertyChanged(); } }
        public IBrush ExplanationColor { get => _explanationColor; set { _explanationColor = value; OnPropertyChanged(); } }
        public bool IsExplanationVisible { get => _isExplanationVisible; set { _isExplanationVisible = value; OnPropertyChanged(); } }
        public bool IsCheckButtonVisible { get => _isCheckButtonVisible; set { _isCheckButtonVisible = value; OnPropertyChanged(); } }
        public bool IsNextButtonVisible { get => _isNextButtonVisible; set { _isNextButtonVisible = value; OnPropertyChanged(); } }
        public bool IsFinalScreenVisible { get => _isFinalScreenVisible; set { _isFinalScreenVisible = value; OnPropertyChanged(); } }
        public string TotalErrorsText => $"Всего допущено ошибок: {_totalErrors}";

        public string Answer0Text => _questions[_currentQuestionIndex].Answers[0].Text;
        public string Answer1Text => _questions[_currentQuestionIndex].Answers[1].Text;
        public string Answer2Text => _questions[_currentQuestionIndex].Answers[2].Text;
        public string Answer3Text => _questions[_currentQuestionIndex].Answers[3].Text;
        public string Answer4Text => _questions[_currentQuestionIndex].Answers[4].Text;
        public string Answer5Text => _questions[_currentQuestionIndex].Answers[5].Text;

        public IBrush Answer0Color => _buttonColors[0];
        public IBrush Answer1Color => _buttonColors[1];
        public IBrush Answer2Color => _buttonColors[2];
        public IBrush Answer3Color => _buttonColors[3];
        public IBrush Answer4Color => _buttonColors[4];
        public IBrush Answer5Color => _buttonColors[5];

        public ICommand AnswerCommand { get; }
        public ICommand CheckQuestion4Command { get; }
        public ICommand NextQuestionCommand { get; }
        public ICommand RestartGameCommand { get; }

        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string? name = null) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        #endregion
    }

    public class RelayCommand : ICommand
    {
        private readonly Action<object?> _execute;
        public RelayCommand(Action<object?> execute) => _execute = execute;
        public bool CanExecute(object? parameter) => true;
        public void Execute(object? parameter) => _execute(parameter);
        public event EventHandler? CanExecuteChanged { add { } remove { } }
    }
}
