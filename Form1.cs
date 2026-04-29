using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.IO;          
using System.Net;         
using System.Net.Sockets; 


namespace laba16
{
    public partial class Form1 : Form
    {
        bool alive = false; // чи буде працювати потік для приймання
        UdpClient client;

        int localPort;
        int remotePort;
        const int TTL = 20;
        string host;
        IPAddress groupAddress;
        string userName; // ім'я користувача в чаті

        public Form1()
        {
            InitializeComponent();
            loginButton.Enabled = true; // кнопка входу
            logoutButton.Enabled = false; // кнопка виходу
            sendButton.Enabled = false; // кнопка отправки
            chatTextBox.ReadOnly = true; // поле для повідомлень
        }

        // обробник натискання кнопки вхід
        private void loginButton_Click(object sender, EventArgs e)
        {
            userName = userNameTextBox.Text;
            userNameTextBox.ReadOnly = true;

            // зчитуємо налаштування з текстових полів 
            host = hostTextBox.Text;
            localPort = int.Parse(portTextBox.Text);
            remotePort = localPort;
            groupAddress = IPAddress.Parse(host);

            try
            {
                client = new UdpClient(localPort);
                // підєднання до групового розсилання
                client.JoinMulticastGroup(groupAddress, TTL);

                // задача на приймання повідомлень
                Task receiveTask = new Task(ReceiveMessages);
                receiveTask.Start();

                // перше повідомлення про вхід нового користувача
                string message = "---- " + userName + " зайшов у чат";
                byte[] data = Encoding.Unicode.GetBytes(message);
                client.Send(data, data.Length, host, remotePort);

                loginButton.Enabled = false;
                logoutButton.Enabled = true;
                sendButton.Enabled = true;

                hostTextBox.ReadOnly = true;
                portTextBox.ReadOnly = true;
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message);
            }
        }

        // метод приймання повідомлення
        private void ReceiveMessages()
        {
            alive = true;
            try
            {
                while (alive)
                {
                    IPEndPoint remoteIp = null;
                    byte[] data = client.Receive(ref remoteIp);
                    string message = Encoding.Unicode.GetString(data);

                    // додаємо отримане повідомлення в кінець текстового поля
                    this.Invoke(new MethodInvoker(() =>
                    {
                        string time = DateTime.Now.ToShortTimeString();
                        chatTextBox.AppendText(time + " " + message + "\r\n");
                    }));
                }
            }
            catch (ObjectDisposedException)
            {
                if (!alive) return;
                throw;
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message);
            }
        }

        // обробник кнопки відправити
        private void sendButton_Click(object sender, EventArgs e)
        {
            try
            {
                string message = String.Format("{0}: {1}", userName, messageTextBox.Text);
                byte[] data = Encoding.Unicode.GetBytes(message);
                client.Send(data, data.Length, host, remotePort);
                messageTextBox.Clear();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message);
            }
        }

        // натискання кнопки вихід
        private void logoutButton_Click(object sender, EventArgs e)
        {
            ExitChat();
        }

        // вихід з чату
        private void ExitChat()
        {
            string message = "---- " + userName + " покинув чат";
            byte[] data = Encoding.Unicode.GetBytes(message);
            client.Send(data, data.Length, host, remotePort);
            client.DropMulticastGroup(groupAddress);
            alive = false;
            client.Close();

            loginButton.Enabled = true;
            logoutButton.Enabled = false;
            sendButton.Enabled = false;
            userNameTextBox.ReadOnly = false;

            hostTextBox.ReadOnly = false;
            portTextBox.ReadOnly = false;
        }

        // закриття форми 
        private void Form1_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (alive)
            {
                ExitChat();
            }
        }


        // зміна шрифту чату
        private void btnChangeFont_Click(object sender, EventArgs e)
        {
            FontDialog fontDialog = new FontDialog();
            fontDialog.Font = chatTextBox.Font; // поточний шрифт

            if (fontDialog.ShowDialog() == DialogResult.OK)
            {
                chatTextBox.Font = fontDialog.Font;
                messageTextBox.Font = fontDialog.Font; 
            }
        }

        // збереження логу чату у файл
        private void btnSaveLog_Click(object sender, EventArgs e)
        {
            SaveFileDialog sfd = new SaveFileDialog();
            sfd.Filter = "Text files (*.txt)|*.txt|All files (*.*)|*.*";
            sfd.FileName = "ChatLog.txt";

            if (sfd.ShowDialog() == DialogResult.OK)
            {
                try
                {
                    File.WriteAllText(sfd.FileName, chatTextBox.Text);
                    MessageBox.Show("Лог чату успішно збережено!", "Успіх", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Помилка збереження файлу: " + ex.Message, "Помилка", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }
    }
}

