using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace Cyberbot
{
    public partial class MainWindow : Window
    {
        private string userName = "";
        private string lastTopic = "";
        private string favouriteTopic = "";
        private readonly Random rnd = new Random();

        // Local JSON file paths
        private readonly string activityFile = "activity.json";
        private readonly string tasksFile = "tasks.json";

        // In-memory collections
        private readonly List<string> activityLog = new List<string>();
        private readonly List<CyberTask> taskList = new List<CyberTask>();
        private readonly List<QuizQuestion> quizQuestions = new List<QuizQuestion>();

        private DateTime lastMessageDate = DateTime.MinValue;

        private bool waitingForName = false;
        private bool waitingForFeeling = false;
        private bool waitingForLearningPermission = false;
        private bool quizActive = false;

        private int currentQuizIndex = 0;
        private int quizScore = 0;

        private readonly PlaySound soundPlayer = new PlaySound();

        private readonly Dictionary<string, string[]> topicTips = new Dictionary<string, string[]>
        {
            { "Password Safety", new[] { "Use strong passwords with letters, numbers, and symbols.", "Never reuse the same password on different accounts.", "Use a password manager to store your passwords safely.", "Enable Multi-Factor Authentication whenever possible." } },
            { "Phishing", new[] { "Be careful of emails asking for personal information.", "Never click links from unknown or suspicious senders.", "Check the sender address before trusting an email.", "Report phishing attempts instead of replying to them." } },
            { "Privacy", new[] { "Limit the personal information you share online.", "Review app permissions regularly.", "Use privacy settings on social media accounts.", "Encrypt sensitive files when storing or sharing them." } },
            { "Safe Browsing", new[] { "Avoid suspicious websites and pop-up downloads.", "Look for HTTPS before entering personal information.", "Don't download files from unknown sources.", "Keep your browser updated." } },
            { "Malware", new[] { "Install trusted antivirus software.", "Don't open unknown email attachments.", "Update your operating system regularly.", "Avoid pirated software because it may contain malware." } },
            { "Ransomware", new[] { "Back up your files regularly.", "Don't click suspicious links or attachments.", "Keep your software patched.", "Use strong security settings to reduce attack risk." } },
            { "VPN", new[] { "Use a VPN when using public Wi-Fi.", "Choose a trusted VPN provider.", "A VPN helps protect your IP address.", "VPNs encrypt your internet traffic." } },
            { "Two-Factor Authentication", new[] { "Enable 2FA on important accounts.", "Use authenticator apps instead of SMS where possible.", "2FA adds an extra layer of protection.", "Never share your 2FA codes with anyone." } }
        };

        public MainWindow()
        {
            InitializeComponent();

            StatusText.Text = "Online";
            StatusText.Foreground = Brushes.Green;

            LoadQuizQuestions();
            LoadData();
            PlayGreetingSound();

            BotMessage("Hello! Welcome to the Cybersecurity Awareness Bot.");
            BotMessage("Please greet me to begin.");
        }

        private void SendButton_Click(object sender, RoutedEventArgs e)
        {
            SendMessage();
        }

        private void UserInput_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                SendMessage();
            }
        }

        private void SendMessage()
        {
            string input = UserInput.Text.Trim();

            if (string.IsNullOrEmpty(input))
            {
                return;
            }

            UserMessage(input);
            UserInput.Clear();
            ProcessInput(input);
        }

        private void PlayGreetingSound()
        {
            soundPlayer.Start("awareness.wav");
        }

        private void AddDateSeparator()
        {
            DateTime today = DateTime.Today;

            if (lastMessageDate.Date != today)
            {
                TextBlock separator = new TextBlock
                {
                    Text = "Today",
                    HorizontalAlignment = HorizontalAlignment.Center,
                    Foreground = Brushes.Gray,
                    FontWeight = FontWeights.Bold,
                    Margin = new Thickness(5)
                };

                ChatPanel.Children.Add(separator);
            }

            lastMessageDate = today;
        }

        private void UserMessage(string text)
        {
            AddDateSeparator();

            Border bubble = new Border
            {
                Background = Brushes.LightPink,
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(10),
                Margin = new Thickness(5),
                HorizontalAlignment = HorizontalAlignment.Right,
                MaxWidth = 360
            };

            StackPanel stack = new StackPanel();

            stack.Children.Add(new TextBlock
            {
                Text = text,
                TextWrapping = TextWrapping.Wrap
            });

            stack.Children.Add(new TextBlock
            {
                Text = DateTime.Now.ToString("HH:mm"),
                FontSize = 10,
                HorizontalAlignment = HorizontalAlignment.Right
            });

            bubble.Child = stack;
            ChatPanel.Children.Add(bubble);
            ChatScroll.ScrollToEnd();
        }

        private async void BotMessage(string text)
        {
            await ShowTyping();
            AddDateSeparator();

            Border bubble = new Border
            {
                Background = Brushes.White,
                BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#F3BBD2")),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(10),
                Margin = new Thickness(5),
                HorizontalAlignment = HorizontalAlignment.Left,
                MaxWidth = 380
            };

            StackPanel stack = new StackPanel();

            stack.Children.Add(new TextBlock
            {
                Text = text,
                TextWrapping = TextWrapping.Wrap
            });

            stack.Children.Add(new TextBlock
            {
                Text = DateTime.Now.ToString("HH:mm"),
                FontSize = 10,
                HorizontalAlignment = HorizontalAlignment.Right
            });

            bubble.Child = stack;
            ChatPanel.Children.Add(bubble);
            ChatScroll.ScrollToEnd();
        }

        private async Task ShowTyping()
        {
            TextBlock typing = new TextBlock
            {
                Text = "Typing...",
                Foreground = Brushes.Gray,
                Margin = new Thickness(5)
            };

            ChatPanel.Children.Add(typing);
            ChatScroll.ScrollToEnd();

            await Task.Delay(800);

            ChatPanel.Children.Remove(typing);
        }

        private void ProcessInput(string input)
        {
            string lowerInput = input.ToLower().Trim();

            if (quizActive)
            {
                CheckQuizAnswer(lowerInput);
                return;
            }

            if (lowerInput.Contains("bye"))
            {
                BotMessage($"Goodbye {userName}!\n\nThank you for using the Cybersecurity Awareness Bot.\n\nStay safe online!");
                StatusText.Text = "Offline";
                StatusText.Foreground = Brushes.Red;
                return;
            }

            if (waitingForName)
            {
                userName = input;
                waitingForName = false;
                waitingForFeeling = true;
                BotMessage($"Nice to know you {userName}! How are you feeling today?");
                return;
            }
        
            if (waitingForFeeling)
            {
                waitingForFeeling = false;
                RespondToFeeling(lowerInput);
                BotMessage("Would you like to learn about cybersecurity? (Yes/No)");
                waitingForLearningPermission = true;
                return;
            }

            if (waitingForLearningPermission)
            {
                waitingForLearningPermission = false;

                if (lowerInput == "yes" || lowerInput.Contains("yes"))
                {
                    BotMessage("Great! Please select a number from the menu.");
                    ShowMainMenu();
                }
                else if (lowerInput == "no" || lowerInput.Contains("no"))
                {
                    BotMessage("Oh no, let me show you the menu anyway.");
                    ShowMainMenu();
                }
                else
                {
                    BotMessage("Please answer Yes or No.");
                    waitingForLearningPermission = true;
                }

                return;
            }

            if (IsGreeting(lowerInput))
            {
                waitingForName = true;
                BotMessage("Hi, what is your name?");
            }
            else if (lowerInput.Contains("my favourite topic") || lowerInput.Contains("my favorite topic"))
            {
                ShowFavouriteTopic();
            }
            else if (lowerInput.Contains("tell me more"))
            {
                TellMeMore();
            }
            else if (lowerInput.Contains("choose another topic") ||
                     lowerInput.Contains("another topic") ||
                     lowerInput.Contains("choose a topic") ||
                     lowerInput.Contains("main menu") ||
                     lowerInput == "menu")
            {
                ShowMainMenu();
            }
            else if (lowerInput.StartsWith("add task"))
            {
                AddTask(input);
            }
            else if (lowerInput.Contains("show tasks"))
            {
                ShowTasks();
            }
            else if (lowerInput.StartsWith("complete task"))
            {
                CompleteTask(lowerInput);
            }
            else if (lowerInput.StartsWith("delete task"))
            {
                DeleteTask(lowerInput);
            }
            else if (lowerInput.Contains("show activity"))
            {
                ShowActivity();
            }
            else if (lowerInput.Contains("start quiz") || lowerInput == "quiz")
            {
                StartQuiz();
            }
            else if (TryShowTopic(lowerInput))
            {
                return;
            }
            else if (IsFeeling(lowerInput))
            {
                RespondToFeeling(lowerInput);
                BotMessage("Would you like to learn about cybersecurity? (Yes/No)");
                waitingForLearningPermission = true;
            }
            else
            {
                BotMessage("I didn't understand that.\n\nTry one of these:\n\n1. Password Safety\n2. Phishing\n3. Privacy\n4. Safe Browsing\n5. Malware\n6. Ransomware\n7. VPN\n8. Two-Factor Authentication\n\nYou can also type:\nTell me more\nChoose another topic\nStart Quiz\nAdd Task [Title] | [Description]\nShow Tasks\nShow Activity");
            }
        }

        private bool IsGreeting(string input)
        {
            return input == "hello" || input == "hi" || input == "hey" || input.Contains("good morning") || input.Contains("good afternoon");
        }

        private bool IsFeeling(string input)
        {
            return input.Contains("good") || input.Contains("great") || input.Contains("fine") || input.Contains("happy") || input.Contains("bad") || input.Contains("sad") || input.Contains("nervous") || input.Contains("worried") || input.Contains("curious") || input.Contains("excited");
        }

        private void RespondToFeeling(string input)
        {
            if (input.Contains("bad") || input.Contains("sad") || input.Contains("nervous") || input.Contains("worried"))
            {
                BotMessage("Sorry to hear that. Learning how to stay safe online might help you feel more confident.");
            }
            else if (input.Contains("curious") || input.Contains("excited"))
            {
                BotMessage("That's great! Cybersecurity is a good topic to be curious about.");
            }
            else
            {
                BotMessage("I'm good as long as you are good.");
            }
        }

        private bool TryShowTopic(string input)
        {
            if (input.Contains("1") || input.Contains("password") || input.Contains("passwords")) { ShowTopic("Password Safety"); return true; }
            if (input.Contains("2") || input.Contains("phishing")) { ShowTopic("Phishing"); return true; }
            if (input.Contains("3") || input.Contains("privacy")) { ShowTopic("Privacy"); return true; }
            if (input.Contains("4") || input.Contains("safe browsing") || input.Contains("browser")) { ShowTopic("Safe Browsing"); return true; }
            if (input.Contains("5") || input.Contains("malware") || input.Contains("virus")) { ShowTopic("Malware"); return true; }
            if (input.Contains("6") || input.Contains("ransomware")) { ShowTopic("Ransomware"); return true; }
            if (input.Contains("7") || input.Contains("vpn")) { ShowTopic("VPN"); return true; }
            if (input.Contains("8") || input.Contains("2fa") || input.Contains("two-factor") || input.Contains("two factor")) { ShowTopic("Two-Factor Authentication"); return true; }
            return false;
        }

        private void ShowMainMenu()
        {
            BotMessage("Please select a number from the menu:\n1. Password Safety\n2. Phishing\n3. Privacy\n4. Safe Browsing\n5. Malware\n6. Ransomware\n7. VPN\n8. Two-Factor Authentication\n\nYou can also type: Start Quiz, Add Task, Show Tasks, or Show Activity.");
        }

        private void ShowTopic(string topic)
        {
            lastTopic = topic;
            favouriteTopic = topic;
            string[] tips = topicTips[topic];
            BotMessage(tips[rnd.Next(tips.Length)]);
            BotMessage($"What would you like to do next?\n\nTell me more on {topic}\nChoose another topic\nStart Quiz\nAdd Task\nShow Tasks\nShow Activity");
            AddActivity($"Viewed {topic}");
        }

        private void TellMeMore()
        {
            if (string.IsNullOrEmpty(lastTopic)) { BotMessage("No topic selected yet. Please choose a topic from the main menu."); return; }
            string[] tips = topicTips[lastTopic];
            BotMessage(tips[rnd.Next(tips.Length)]);
            BotMessage($"What would you like to do next?\n\nTell me more on {lastTopic}\nChoose another topic\nStart Quiz\nAdd Task\nShow Tasks\nShow Activity");
        }

        private void ShowFavouriteTopic()
        {
            if (string.IsNullOrEmpty(favouriteTopic)) BotMessage("You do not have a favourite topic yet. Choose a topic first.");
            else BotMessage($"Your favourite topic is {favouriteTopic}.");
        }

        private void LoadData()
        {
            if (File.Exists(activityFile))
            {
                string json = File.ReadAllText(activityFile);
                List<string>? savedActivity = JsonSerializer.Deserialize<List<string>>(json);
                if (savedActivity != null) { activityLog.Clear(); activityLog.AddRange(savedActivity); }
            }

            if (File.Exists(tasksFile))
            {
                try
                {
                    string json = File.ReadAllText(tasksFile);
                    List<CyberTask>? savedTasks = JsonSerializer.Deserialize<List<CyberTask>>(json);
                    if (savedTasks != null) { taskList.Clear(); taskList.AddRange(savedTasks); }
                }
                catch (Exception ex)
                {
                    BotMessage($"Error reading tasks data file: {ex.Message}");
                }
            }
        }

        private void SaveData()
        {
            File.WriteAllText(activityFile, JsonSerializer.Serialize(activityLog, new JsonSerializerOptions { WriteIndented = true }));
            File.WriteAllText(tasksFile, JsonSerializer.Serialize(taskList, new JsonSerializerOptions { WriteIndented = true }));
        }

        private void AddTask(string input)
        {
            string content = input.Substring("add task".Length).Trim();
            if (string.IsNullOrEmpty(content))
            {
                BotMessage("Please type a task. Example: Add Task Setup 2FA | Protect account with multi-factor authentication");
                return;
            }

            string title = content;
            string description = "No description provided.";

            if (content.Contains("|"))
            {
                string[] parts = content.Split('|');
                title = parts[0].Trim();
                description = parts[1].Trim();
            }

            DateTime reminderDate = DateTime.Today.AddDays(7);

            int nextId = 1;
            if (taskList.Count > 0)
            {
                nextId = taskList.Select(t => t.Id).Max() + 1;
            }

            CyberTask newTask = new CyberTask
            {
                Id = nextId,
                Title = title,
                Description = description,
                Completed = false,
                ReminderDate = reminderDate
            };

            taskList.Add(newTask);
            SaveData();

            AddActivity($"Added JSON Task: {title}");
            BotMessage($"Task successfully saved to your local JSON file!\n\nID: {newTask.Id}\nTitle: {title}\nDescription: {description}\nReminder: {reminderDate:dd MMMM yyyy}");
        }

        private void ShowTasks()
        {
            if (taskList.Count == 0)
            {
                BotMessage("Your local JSON file doesn't have any tasks logged yet.");
                return;
            }

            string message = "Your active cybersecurity tasks (Local JSON file):\n\n";
            foreach (var task in taskList)
            {
                string status = task.Completed ? "✅ Completed" : "❌ Not completed";
                message += $"ID: {task.Id}\nTitle: {task.Title}\nDescription: {task.Description}\nStatus: {status}\nReminder: {task.ReminderDate:dd MMMM yyyy}\n\n";
            }

            BotMessage(message.Trim());
        }

        private void CompleteTask(string input)
        {
            int id = GetNumberFromInput(input);
            if (id == -1) { BotMessage("Please specify a valid task ID number to complete."); return; }

            var task = taskList.FirstOrDefault(t => t.Id == id);

            if (task != null)
            {
                task.Completed = true;
                SaveData();
                AddActivity($"Completed JSON Task ID: {id}");
                BotMessage($"Task #{id} successfully marked as completed!");
            }
            else
            {
                BotMessage($"Could not locate a task matching ID {id} in the JSON file.");
            }
        }

        private void DeleteTask(string input)
        {
            int id = GetNumberFromInput(input);
            if (id == -1) { BotMessage("Please specify a valid task ID number to delete."); return; }

            var task = taskList.FirstOrDefault(t => t.Id == id);

            if (task != null)
            {
                taskList.Remove(task);
                SaveData();
                AddActivity($"Deleted JSON Task ID: {id}");
                BotMessage($"Task #{id} permanently scrubbed from the local JSON file.");
            }
            else
            {
                BotMessage($"Could not locate a task matching ID {id} in the JSON file.");
            }
        }

        private int GetNumberFromInput(string input)
        {
            string number = new string(input.Where(char.IsDigit).ToArray());
            return int.TryParse(number, out int id) ? id : -1;
        }

        private void AddActivity(string action)
        {
            activityLog.Add($"{DateTime.Now:dd MMM yyyy HH:mm} - {action}");
            SaveData();
        }

        private void ShowActivity()
        {
            if (activityLog.Count == 0) { BotMessage("No activity recorded yet."); return; }
            BotMessage("Activity Log:\n\n" + string.Join("\n", activityLog));
        }

        private void LoadQuizQuestions()
        {
            quizQuestions.Add(new QuizQuestion { Question = "What makes a strong password?", OptionA = "Your name", OptionB = "123456", OptionC = "Letters, numbers, and symbols", OptionD = "Your birthday", CorrectAnswer = "c" });
            quizQuestions.Add(new QuizQuestion { Question = "What is phishing?", OptionA = "A safe update", OptionB = "A scam to steal information", OptionC = "A backup method", OptionD = "A password tool", CorrectAnswer = "b" });
            quizQuestions.Add(new QuizQuestion { Question = "What does 2FA add?", OptionA = "Extra security", OptionB = "More adverts", OptionC = "Slower internet", OptionD = "Free storage", CorrectAnswer = "a" });
            quizQuestions.Add(new QuizQuestion { Question = "Which website is safer?", OptionA = "HTTP only", OptionB = "HTTPS", OptionC = "Unknown pop-up site", OptionD = "Random download site", CorrectAnswer = "b" });
            quizQuestions.Add(new QuizQuestion { Question = "What should you do with suspicious attachments?", OptionA = "Open them", OptionB = "Forward them", OptionC = "Ignore or report them", OptionD = "Download them", CorrectAnswer = "c" });
        }

        private void StartQuiz()
        {
            quizActive = true; currentQuizIndex = 0; quizScore = 0;
            AddActivity("Started Quiz"); AskQuizQuestion();
        }

        private void AskQuizQuestion()
        {
            QuizQuestion q = quizQuestions[currentQuizIndex];
            BotMessage($"Question {currentQuizIndex + 1}/{quizQuestions.Count}\n\n{q.Question}\n\nA. {q.OptionA}\nB. {q.OptionB}\nC. {q.OptionC}\nD. {q.OptionD}");
        }

        private void CheckQuizAnswer(string answer)
        {
            QuizQuestion q = quizQuestions[currentQuizIndex];
            if (answer == q.CorrectAnswer || answer.StartsWith(q.CorrectAnswer)) { quizScore++; BotMessage("Correct answer."); }
            else BotMessage($"Incorrect. The correct answer was {q.CorrectAnswer.ToUpper()}.");
            currentQuizIndex++;

            if (currentQuizIndex < quizQuestions.Count) AskQuizQuestion();
            else
            {
                quizActive = false; AddActivity($"Finished Quiz with score {quizScore}/{quizQuestions.Count}");
                BotMessage($"Quiz complete!\n\nYour final score is {quizScore}/{quizQuestions.Count}.");
                BotMessage("What would you like to do next?\n\nChoose a topic\nStart Quiz\nAdd Task\nShow Tasks\nShow Activity");
            }
        }

        protected override void OnClosed(EventArgs e)
        {
            base.OnClosed(e); soundPlayer.Dispose();
        }
    }
}