using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace blackjack
{
    /// <summary>
    /// Displays the saved high score list. Ported from the C++ high_score form:
    /// loads three-line records (date, player name, five scores) from
    /// save_game.txt and renders them in a table.
    /// </summary>
    public partial class HighScoreForm : Form
    {
        private const string SAVE_GAME_FILE = "save_game.txt";

        private List<HighScoreEntry> saveGameList;

        public HighScoreForm()
        {
            InitializeComponent();
            saveGameList = new List<HighScoreEntry>();
        }

        /// <summary>
        /// Writes the score table to the screen.
        /// </summary>
        private void WriteScoreTable()
        {
            StringBuilder buffer = new StringBuilder();

            foreach (HighScoreEntry entry in saveGameList)
            {
                buffer.Append(" ")
                      .Append(entry.Date)
                      .Append(" ")
                      .Append(entry.PlayerName)
                      .Append(" ")
                      .Append(entry.PlayerScore)
                      .Append(" ")
                      .Append(entry.ComputerScore)
                      .Append("\n\n\n");
            }

            highScoreTable.Text = buffer.ToString();
        }

        /// <summary>
        /// Loads the saved games from save_game.txt and writes the score table.
        /// Each record is three lines: the date, the player name, then five
        /// space separated numbers (player score, computer score, player wins,
        /// computer wins, none wins).
        /// </summary>
        private void LoadSaveGame()
        {
            try
            {
                if (File.Exists(SAVE_GAME_FILE))
                {
                    using (StreamReader fin = new StreamReader(SAVE_GAME_FILE))
                    {
                        string? line;
                        while ((line = fin.ReadLine()) != null)
                        {
                            HighScoreEntry entry = new HighScoreEntry();
                            entry.Date = line;
                            entry.PlayerName = fin.ReadLine() ?? "";

                            string? scores = fin.ReadLine();
                            if (scores == null)
                            {
                                break; // Incomplete record.
                            }

                            string[] parts = scores.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                            if (parts.Length < 5)
                            {
                                break; // Incomplete record.
                            }

                            entry.PlayerScore = int.Parse(parts[0]);
                            entry.ComputerScore = int.Parse(parts[1]);
                            entry.PlayerWin = int.Parse(parts[2]);
                            entry.ComputerWin = int.Parse(parts[3]);
                            entry.NoneWin = int.Parse(parts[4]);

                            saveGameList.Add(entry);
                        }
                    }
                }
            }
            catch
            {
                // If the file cannot be read, show whatever was parsed so far.
            }

            WriteScoreTable(); // write the score table to the screen
        }

        private void HighScoreForm_Load(object sender, EventArgs e)
        {
            LoadSaveGame();
        }

        private void InitializeComponent()
        {
            this.label1 = new Label();
            this.label2 = new Label();
            this.label3 = new Label();
            this.label4 = new Label();
            this.highScoreTable = new Label();
            this.SuspendLayout();

            //
            // label1
            //
            this.label1.Font = new Font("Microsoft Sans Serif", 9.75F, FontStyle.Bold, GraphicsUnit.Point, ((byte)(0)));
            this.label1.Location = new Point(176, 8);
            this.label1.Name = "label1";
            this.label1.Size = new Size(176, 32);
            this.label1.TabIndex = 0;
            this.label1.Text = "Player Name";
            this.label1.TextAlign = ContentAlignment.MiddleCenter;

            //
            // label2
            //
            this.label2.Font = new Font("Microsoft Sans Serif", 9.75F, FontStyle.Bold, GraphicsUnit.Point, ((byte)(0)));
            this.label2.Location = new Point(352, 8);
            this.label2.Name = "label2";
            this.label2.Size = new Size(176, 32);
            this.label2.TabIndex = 1;
            this.label2.Text = "Player Score";
            this.label2.TextAlign = ContentAlignment.MiddleCenter;

            //
            // label3
            //
            this.label3.Font = new Font("Microsoft Sans Serif", 9.75F, FontStyle.Bold, GraphicsUnit.Point, ((byte)(0)));
            this.label3.Location = new Point(528, 8);
            this.label3.Name = "label3";
            this.label3.Size = new Size(176, 32);
            this.label3.TabIndex = 2;
            this.label3.Text = "Computer Score";
            this.label3.TextAlign = ContentAlignment.MiddleCenter;

            //
            // label4
            //
            this.label4.Font = new Font("Microsoft Sans Serif", 9.75F, FontStyle.Bold, GraphicsUnit.Point, ((byte)(0)));
            this.label4.Location = new Point(0, 8);
            this.label4.Name = "label4";
            this.label4.Size = new Size(176, 32);
            this.label4.TabIndex = 3;
            this.label4.Text = "Date";
            this.label4.TextAlign = ContentAlignment.MiddleCenter;

            //
            // highScoreTable
            //
            this.highScoreTable.Location = new Point(31, 55);
            this.highScoreTable.Name = "high_score_table";
            this.highScoreTable.Size = new Size(659, 372);
            this.highScoreTable.TabIndex = 4;

            //
            // HighScoreForm
            //
            this.AutoScaleMode = AutoScaleMode.Font;
            this.BackColor = Color.ForestGreen;
            this.ClientSize = new Size(704, 441);
            this.Controls.Add(this.highScoreTable);
            this.Controls.Add(this.label4);
            this.Controls.Add(this.label3);
            this.Controls.Add(this.label2);
            this.Controls.Add(this.label1);
            this.Icon = new Icon(Path.Combine(AppContext.BaseDirectory, "blackjack.ico"));
            this.Name = "HighScoreForm";
            this.Text = "SV Blackjack High Score List";
            this.Load += new EventHandler(this.HighScoreForm_Load);
            this.ResumeLayout(false);
        }

        private Label label1;
        private Label label2;
        private Label label3;
        private Label label4;
        private Label highScoreTable;
    }
}