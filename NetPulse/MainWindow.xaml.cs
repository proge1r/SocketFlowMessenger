using System.Windows;
using System.Windows.Input;
using System.Threading.Tasks;
using SocketFlow.Client.Controllers;
using SocketFlow.Client.Models;

namespace SocketFlow.Client
{
    public partial class MainWindow : Window
    {
        private NetworkController _controller;
        private bool _isRegistered = false;

        public MainWindow()
        {
            InitializeComponent();
            _controller = new NetworkController();

            _controller.OnMessageReceived += AddMessageToChat;

            _controller.OnUsersUpdated += UpdateUserList;

            Task.Run(() => _controller.StartListeningAsync());
        }

        private void AddMessageToChat(ChatMessage message)
        {
            Dispatcher.Invoke(() => {
                ChatListBox.Items.Add($"{message.Time:HH:mm} [{message.Name}]: {message.Msg}");
                ChatListBox.ScrollIntoView(ChatListBox.Items[ChatListBox.Items.Count - 1]);
            });
        }

        private void UpdateUserList(List<string> users)
        {
            Dispatcher.Invoke(() => {
                UsersListBox.ItemsSource = users;
            });
        }

        private async void SendBtn_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(UserNameBox.Text))
            {
                MessageBox.Show("Please enter your name first!");
                return;
            }

            if (!_isRegistered)
            {
                await _controller.ConnectToServerAsync(UserNameBox.Text);
                _isRegistered = true;
                UserNameBox.IsEnabled = false;
            }

            if (!string.IsNullOrEmpty(MessageTextBox.Text))
            {
                await _controller.SendBroadcastAsync(UserNameBox.Text, MessageTextBox.Text);
                MessageTextBox.Clear();
            }
        }

        private void UsersListBox_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (UsersListBox.SelectedItem is string targetUser)
            {
                if (targetUser == UserNameBox.Text) return;

                var result = MessageBox.Show($"Open private TCP channel with {targetUser}?", "Private Chat", MessageBoxButton.YesNo);

                if (result == MessageBoxResult.Yes)
                {
                    ChatListBox.Items.Add($"--- System: Private TCP link established with {targetUser} ---");
                }
            }
        }
    }
}