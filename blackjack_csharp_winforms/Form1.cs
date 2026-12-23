using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Windows.Forms;
using nac.CardGame;
using nac.CardGame.Blackjack;

namespace blackjack
{
    public partial class Form1 : Form
    {
        private BlackjackGame game;
        private ImageList cardlist;

        // nac.CardImage slot names (cached at load) + the card-back slot name.
        private IReadOnlyList<string> slotNames = Array.Empty<string>();
        private string cardBackSlotName = "";

        public Form1()
        {
            game = new BlackjackGame();
            InitializeComponent();
        }

        private void InitializeComponent()
        {
            this.components = new System.ComponentModel.Container();
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(Form1));

            this.cardlist = new System.Windows.Forms.ImageList(this.components);
            this.MainMenuStrip = new System.Windows.Forms.MenuStrip();
            this.gameMenu = new System.Windows.Forms.ToolStripMenuItem();
            this.newGameItem = new System.Windows.Forms.ToolStripMenuItem();
            this.undoItem = new System.Windows.Forms.ToolStripMenuItem();
            this.highscoreMenu = new System.Windows.Forms.ToolStripMenuItem();
            this.exitItem = new System.Windows.Forms.ToolStripMenuItem();
            this.helpMenu = new System.Windows.Forms.ToolStripMenuItem();
            this.aboutItem = new System.Windows.Forms.ToolStripMenuItem();

            this.handTextbox = new System.Windows.Forms.Label();
            this.playerwinTextbox = new System.Windows.Forms.Label();
            this.computerwinTextbox = new System.Windows.Forms.Label();
            this.PlayerWinLabel = new System.Windows.Forms.Label();
            this.ComputerWinLabel = new System.Windows.Forms.Label();
            this.playerscoreTextbox = new System.Windows.Forms.Label();
            this.computerscoreTextbox = new System.Windows.Forms.Label();
            this.ComputerScoreLabel = new System.Windows.Forms.Label();
            this.PlayerScoreLabel = new System.Windows.Forms.Label();
            this.hit_button = new System.Windows.Forms.Button();
            this.stay_button = new System.Windows.Forms.Button();
            this.main_statusbar = new System.Windows.Forms.StatusStrip();
            this.statusLabel = new System.Windows.Forms.ToolStripStatusLabel();

            this.card_drawn = new System.Windows.Forms.PictureBox();
            this.card1 = new System.Windows.Forms.PictureBox();
            this.card2 = new System.Windows.Forms.PictureBox();
            this.card3 = new System.Windows.Forms.PictureBox();
            this.card4 = new System.Windows.Forms.PictureBox();
            this.card5 = new System.Windows.Forms.PictureBox();
            this.card6 = new System.Windows.Forms.PictureBox();
            this.card7 = new System.Windows.Forms.PictureBox();
            this.card8 = new System.Windows.Forms.PictureBox();
            this.card9 = new System.Windows.Forms.PictureBox();
            this.card10 = new System.Windows.Forms.PictureBox();
            this.card11 = new System.Windows.Forms.PictureBox();

            this.bonus_card1 = new System.Windows.Forms.PictureBox();
            this.bonus_card2 = new System.Windows.Forms.PictureBox();
            this.bonus_card3 = new System.Windows.Forms.PictureBox();
            this.bonus_card4 = new System.Windows.Forms.PictureBox();

            this.CardCountLabel = new System.Windows.Forms.Label();
            this.cardcount_textbox = new System.Windows.Forms.Label();
            this.none_wins_label = new System.Windows.Forms.Label();
            this.nonewins_textbox = new System.Windows.Forms.Label();
            this.label1 = new System.Windows.Forms.Label();
            this.number_games_textbox = new System.Windows.Forms.Label();

            ((System.ComponentModel.ISupportInitialize)(this.card_drawn)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.card1)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.card2)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.card3)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.card4)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.card5)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.card6)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.card7)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.card8)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.card9)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.card10)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.card11)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.bonus_card1)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.bonus_card2)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.bonus_card3)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.bonus_card4)).BeginInit();
            this.SuspendLayout();

            // MainMenuStrip
            this.MainMenuStrip.Items.AddRange(new System.Windows.Forms.ToolStripItem[] {
                this.gameMenu,
                this.helpMenu});
            this.MainMenuStrip.Location = new System.Drawing.Point(0, 0);
            this.MainMenuStrip.Name = "MainMenuStrip";
            this.MainMenuStrip.Size = new System.Drawing.Size(728, 24);
            this.MainMenuStrip.TabIndex = 0;
            this.MainMenuStrip.Text = "menuStrip1";

            // gameMenu
            this.gameMenu.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] {
                this.newGameItem,
                this.undoItem,
                this.highscoreMenu,
                this.exitItem});
            this.gameMenu.Name = "gameMenu";
            this.gameMenu.Size = new System.Drawing.Size(50, 20);
            this.gameMenu.Text = "&Game";

            // newGameItem
            this.newGameItem.Name = "newGameItem";
            this.newGameItem.ShortcutKeys = ((System.Windows.Forms.Keys)((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.N)));
            this.newGameItem.Size = new System.Drawing.Size(152, 22);
            this.newGameItem.Text = "&New Game";
            this.newGameItem.Click += new System.EventHandler(this.NewGame_item_Click);

            // undoItem
            this.undoItem.Name = "undoItem";
            this.undoItem.ShortcutKeys = ((System.Windows.Forms.Keys)((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.U)));
            this.undoItem.Size = new System.Drawing.Size(152, 22);
            this.undoItem.Text = "&Undo";
            this.undoItem.Click += new System.EventHandler(this.undo_item_Click);

            // highscoreMenu
            this.highscoreMenu.Name = "highscoreMenu";
            this.highscoreMenu.Size = new System.Drawing.Size(152, 22);
            this.highscoreMenu.Text = "&High Score List";
            this.highscoreMenu.Click += new System.EventHandler(this.highscore_menu_Click);

            // exitItem
            this.exitItem.Name = "exitItem";
            this.exitItem.ShortcutKeys = ((System.Windows.Forms.Keys)((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.E)));
            this.exitItem.Size = new System.Drawing.Size(152, 22);
            this.exitItem.Text = "E&xit";
            this.exitItem.Click += new System.EventHandler(this.menuItem3_Click);

            // helpMenu
            this.helpMenu.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] {
                this.aboutItem});
            this.helpMenu.Name = "helpMenu";
            this.helpMenu.Size = new System.Drawing.Size(44, 20);
            this.helpMenu.Text = "&Help";

            // aboutItem
            this.aboutItem.Name = "aboutItem";
            this.aboutItem.Size = new System.Drawing.Size(152, 22);
            this.aboutItem.Text = "&About";
            this.aboutItem.Click += new System.EventHandler(this.menuItem3_Click_1);

            // hand_textbox
            this.handTextbox.AutoSize = true;
            this.handTextbox.BackColor = System.Drawing.Color.Transparent;
            this.handTextbox.ForeColor = System.Drawing.SystemColors.ControlText;
            this.handTextbox.Location = new System.Drawing.Point(528, 40);
            this.handTextbox.Name = "hand_textbox";
            this.handTextbox.Size = new System.Drawing.Size(192, 88);
            this.handTextbox.TabIndex = 0;
            this.handTextbox.Text = "0";

            // playerwin_textbox
            this.playerwinTextbox.AutoSize = true;
            this.playerwinTextbox.BackColor = System.Drawing.Color.Transparent;
            this.playerwinTextbox.ForeColor = System.Drawing.Color.Black;
            this.playerwinTextbox.Location = new System.Drawing.Point(371, 89);
            this.playerwinTextbox.Name = "playerwin_textbox";
            this.playerwinTextbox.Size = new System.Drawing.Size(116, 28);
            this.playerwinTextbox.TabIndex = 4;
            this.playerwinTextbox.Text = "0";

            // computerwin_textbox
            this.computerwinTextbox.AutoSize = true;
            this.computerwinTextbox.BackColor = System.Drawing.Color.Transparent;
            this.computerwinTextbox.ForeColor = System.Drawing.SystemColors.ControlText;
            this.computerwinTextbox.Location = new System.Drawing.Point(371, 44);
            this.computerwinTextbox.Name = "computerwin_textbox";
            this.computerwinTextbox.Size = new System.Drawing.Size(116, 28);
            this.computerwinTextbox.TabIndex = 5;
            this.computerwinTextbox.Text = "0";

            // PlayerWinLabel
            this.PlayerWinLabel.FlatStyle = System.Windows.Forms.FlatStyle.Popup;
            this.PlayerWinLabel.Font = new System.Drawing.Font("Arial Black", 8.25F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.PlayerWinLabel.Location = new System.Drawing.Point(280, 80);
            this.PlayerWinLabel.Name = "PlayerWinLabel";
            this.PlayerWinLabel.Size = new System.Drawing.Size(72, 36);
            this.PlayerWinLabel.TabIndex = 6;
            this.PlayerWinLabel.Text = "Player Wins";

            // ComputerWinLabel
            this.ComputerWinLabel.FlatStyle = System.Windows.Forms.FlatStyle.Popup;
            this.ComputerWinLabel.Font = new System.Drawing.Font("Arial Black", 8.25F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.ComputerWinLabel.Location = new System.Drawing.Point(280, 39);
            this.ComputerWinLabel.Name = "ComputerWinLabel";
            this.ComputerWinLabel.Size = new System.Drawing.Size(72, 32);
            this.ComputerWinLabel.TabIndex = 7;
            this.ComputerWinLabel.Text = "Computer Wins";

            // playerscore_textbox
            this.playerscoreTextbox.AutoSize = true;
            this.playerscoreTextbox.BackColor = System.Drawing.Color.Transparent;
            this.playerscoreTextbox.ForeColor = System.Drawing.SystemColors.ControlText;
            this.playerscoreTextbox.Location = new System.Drawing.Point(120, 89);
            this.playerscoreTextbox.Name = "playerscore_textbox";
            this.playerscoreTextbox.Size = new System.Drawing.Size(116, 28);
            this.playerscoreTextbox.TabIndex = 8;
            this.playerscoreTextbox.Text = "0";

            // computerscore_textbox
            this.computerscoreTextbox.AutoSize = true;
            this.computerscoreTextbox.BackColor = System.Drawing.Color.Transparent;
            this.computerscoreTextbox.ForeColor = System.Drawing.SystemColors.ControlText;
            this.computerscoreTextbox.Location = new System.Drawing.Point(120, 44);
            this.computerscoreTextbox.Name = "computerscore_textbox";
            this.computerscoreTextbox.Size = new System.Drawing.Size(116, 28);
            this.computerscoreTextbox.TabIndex = 9;
            this.computerscoreTextbox.Text = "0";

            // ComputerScoreLabel
            this.ComputerScoreLabel.FlatStyle = System.Windows.Forms.FlatStyle.Popup;
            this.ComputerScoreLabel.Font = new System.Drawing.Font("Arial Black", 8.25F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.ComputerScoreLabel.Location = new System.Drawing.Point(16, 39);
            this.ComputerScoreLabel.Name = "ComputerScoreLabel";
            this.ComputerScoreLabel.Size = new System.Drawing.Size(72, 40);
            this.ComputerScoreLabel.TabIndex = 10;
            this.ComputerScoreLabel.Text = "Computer Score";

            // PlayerScoreLabel
            this.PlayerScoreLabel.FlatStyle = System.Windows.Forms.FlatStyle.Popup;
            this.PlayerScoreLabel.Font = new System.Drawing.Font("Arial Black", 8.25F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.PlayerScoreLabel.Location = new System.Drawing.Point(16, 88);
            this.PlayerScoreLabel.Name = "PlayerScoreLabel";
            this.PlayerScoreLabel.Size = new System.Drawing.Size(72, 40);
            this.PlayerScoreLabel.TabIndex = 11;
            this.PlayerScoreLabel.Text = "Player Score";

            // hit_button
            this.hit_button.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.hit_button.Font = new System.Drawing.Font("Arial Black", 14.25F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.hit_button.Location = new System.Drawing.Point(296, 400);
            this.hit_button.Name = "hit_button";
            this.hit_button.Size = new System.Drawing.Size(104, 40);
            this.hit_button.TabIndex = 12;
            this.hit_button.Text = "Hit";
            this.hit_button.Click += new System.EventHandler(this.hit_button_Click);

            // stay_button
            this.stay_button.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.stay_button.Font = new System.Drawing.Font("Arial Black", 14.25F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.stay_button.Location = new System.Drawing.Point(416, 400);
            this.stay_button.Name = "stay_button";
            this.stay_button.Size = new System.Drawing.Size(104, 40);
            this.stay_button.TabIndex = 13;
            this.stay_button.Text = "Stay";
            this.stay_button.Click += new System.EventHandler(this.stay_button_Click);

            // main_statusbar
            this.main_statusbar.Items.AddRange(new System.Windows.Forms.ToolStripItem[] {
                this.statusLabel});
            this.main_statusbar.Location = new System.Drawing.Point(0, 451);
            this.main_statusbar.Name = "main_statusbar";
            this.main_statusbar.Size = new System.Drawing.Size(728, 22);
            this.main_statusbar.TabIndex = 14;
            this.main_statusbar.BackColor = System.Drawing.Color.Black;

            // statusLabel
            this.statusLabel.Name = "statusLabel";
            this.statusLabel.Size = new System.Drawing.Size(713, 17);
            this.statusLabel.Spring = true;
            this.statusLabel.Text = "";
            // Make the status message stand out: bold red on black.
            this.statusLabel.BackColor = System.Drawing.Color.Black;
            this.statusLabel.ForeColor = System.Drawing.Color.Red;
            this.statusLabel.Font = new System.Drawing.Font(this.Font, System.Drawing.FontStyle.Bold);

            // card_drawn
            this.card_drawn.Location = new System.Drawing.Point(16, 184);
            this.card_drawn.Name = "card_drawn";
            this.card_drawn.Size = new System.Drawing.Size(71, 96);
            this.card_drawn.TabIndex = 15;
            this.card_drawn.TabStop = false;

            // card1
            this.card1.Location = new System.Drawing.Point(96, 184);
            this.card1.Name = "card1";
            this.card1.Size = new System.Drawing.Size(71, 96);
            this.card1.TabIndex = 26;
            this.card1.TabStop = false;

            // card2
            this.card2.Location = new System.Drawing.Point(176, 184);
            this.card2.Name = "card2";
            this.card2.Size = new System.Drawing.Size(71, 96);
            this.card2.TabIndex = 17;
            this.card2.TabStop = false;

            // card3
            this.card3.Location = new System.Drawing.Point(256, 184);
            this.card3.Name = "card3";
            this.card3.Size = new System.Drawing.Size(71, 96);
            this.card3.TabIndex = 18;
            this.card3.TabStop = false;

            // card4
            this.card4.Location = new System.Drawing.Point(336, 184);
            this.card4.Name = "card4";
            this.card4.Size = new System.Drawing.Size(71, 96);
            this.card4.TabIndex = 21;
            this.card4.TabStop = false;

            // card5
            this.card5.Location = new System.Drawing.Point(416, 184);
            this.card5.Name = "card5";
            this.card5.Size = new System.Drawing.Size(71, 96);
            this.card5.TabIndex = 22;
            this.card5.TabStop = false;

            // card6
            this.card6.Location = new System.Drawing.Point(16, 288);
            this.card6.Name = "card6";
            this.card6.Size = new System.Drawing.Size(71, 96);
            this.card6.TabIndex = 20;
            this.card6.TabStop = false;

            // card7
            this.card7.Location = new System.Drawing.Point(96, 288);
            this.card7.Name = "card7";
            this.card7.Size = new System.Drawing.Size(71, 96);
            this.card7.TabIndex = 19;
            this.card7.TabStop = false;

            // card8
            this.card8.Location = new System.Drawing.Point(176, 288);
            this.card8.Name = "card8";
            this.card8.Size = new System.Drawing.Size(71, 96);
            this.card8.TabIndex = 23;
            this.card8.TabStop = false;

            // card9
            this.card9.Location = new System.Drawing.Point(256, 288);
            this.card9.Name = "card9";
            this.card9.Size = new System.Drawing.Size(71, 96);
            this.card9.TabIndex = 24;
            this.card9.TabStop = false;

            // card10
            this.card10.Location = new System.Drawing.Point(336, 288);
            this.card10.Name = "card10";
            this.card10.Size = new System.Drawing.Size(71, 96);
            this.card10.TabIndex = 25;
            this.card10.TabStop = false;

            // card11
            this.card11.Location = new System.Drawing.Point(416, 288);
            this.card11.Name = "card11";
            this.card11.Size = new System.Drawing.Size(71, 96);
            this.card11.TabIndex = 31;
            this.card11.TabStop = false;

            // bonus_card1
            this.bonus_card1.Location = new System.Drawing.Point(560, 184);
            this.bonus_card1.Name = "bonus_card1";
            this.bonus_card1.Size = new System.Drawing.Size(71, 96);
            this.bonus_card1.TabIndex = 27;
            this.bonus_card1.TabStop = false;
            this.bonus_card1.Click += new System.EventHandler(this.bonus_card1_Click);

            // bonus_card2
            this.bonus_card2.Location = new System.Drawing.Point(640, 184);
            this.bonus_card2.Name = "bonus_card2";
            this.bonus_card2.Size = new System.Drawing.Size(71, 96);
            this.bonus_card2.TabIndex = 29;
            this.bonus_card2.TabStop = false;
            this.bonus_card2.Click += new System.EventHandler(this.bonus_card2_Click);

            // bonus_card3
            this.bonus_card3.Location = new System.Drawing.Point(560, 288);
            this.bonus_card3.Name = "bonus_card3";
            this.bonus_card3.Size = new System.Drawing.Size(71, 96);
            this.bonus_card3.TabIndex = 28;
            this.bonus_card3.TabStop = false;
            this.bonus_card3.Click += new System.EventHandler(this.bonus_card3_Click);

            // bonus_card4
            this.bonus_card4.Location = new System.Drawing.Point(640, 288);
            this.bonus_card4.Name = "bonus_card4";
            this.bonus_card4.Size = new System.Drawing.Size(71, 96);
            this.bonus_card4.TabIndex = 30;
            this.bonus_card4.TabStop = false;
            this.bonus_card4.Click += new System.EventHandler(this.bonus_card4_Click);

            // CardCountLabel
            this.CardCountLabel.BackColor = System.Drawing.Color.ForestGreen;
            this.CardCountLabel.FlatStyle = System.Windows.Forms.FlatStyle.Popup;
            this.CardCountLabel.Font = new System.Drawing.Font("Arial Black", 8.25F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.CardCountLabel.Location = new System.Drawing.Point(16, 144);
            this.CardCountLabel.Name = "CardCountLabel";
            this.CardCountLabel.Size = new System.Drawing.Size(96, 24);
            this.CardCountLabel.TabIndex = 3;
            this.CardCountLabel.Text = "Card Count";

            // cardcount_textbox
            this.cardcount_textbox.AutoSize = true;
            this.cardcount_textbox.BackColor = System.Drawing.Color.Transparent;
            this.cardcount_textbox.ForeColor = System.Drawing.SystemColors.ControlText;
            this.cardcount_textbox.Location = new System.Drawing.Point(120, 144);
            this.cardcount_textbox.Name = "cardcount_textbox";
            this.cardcount_textbox.Size = new System.Drawing.Size(116, 28);
            this.cardcount_textbox.TabIndex = 2;
            this.cardcount_textbox.Text = "0";

            // none_wins_label
            this.none_wins_label.FlatStyle = System.Windows.Forms.FlatStyle.Popup;
            this.none_wins_label.Font = new System.Drawing.Font("Arial Black", 8.25F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.none_wins_label.Location = new System.Drawing.Point(280, 128);
            this.none_wins_label.Name = "none_wins_label";
            this.none_wins_label.Size = new System.Drawing.Size(72, 40);
            this.none_wins_label.TabIndex = 32;
            this.none_wins_label.Text = "None       Wins";

            // nonewins_textbox
            this.nonewins_textbox.AutoSize = true;
            this.nonewins_textbox.BackColor = System.Drawing.Color.Transparent;
            this.nonewins_textbox.ForeColor = System.Drawing.SystemColors.ControlText;
            this.nonewins_textbox.Location = new System.Drawing.Point(371, 136);
            this.nonewins_textbox.Name = "nonewins_textbox";
            this.nonewins_textbox.Size = new System.Drawing.Size(116, 28);
            this.nonewins_textbox.TabIndex = 33;
            this.nonewins_textbox.Text = "0";

            // label1
            this.label1.FlatStyle = System.Windows.Forms.FlatStyle.Popup;
            this.label1.Font = new System.Drawing.Font("Arial Black", 8.25F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.label1.Location = new System.Drawing.Point(557, 400);
            this.label1.Name = "label1";
            this.label1.Size = new System.Drawing.Size(72, 32);
            this.label1.TabIndex = 34;
            this.label1.Text = "Number Games";

            // number_games_textbox
            this.number_games_textbox.AutoSize = true;
            this.number_games_textbox.BackColor = System.Drawing.Color.Transparent;
            this.number_games_textbox.ForeColor = System.Drawing.SystemColors.ControlText;
            this.number_games_textbox.Location = new System.Drawing.Point(616, 404);
            this.number_games_textbox.Name = "number_games_textbox";
            this.number_games_textbox.Size = new System.Drawing.Size(100, 28);
            this.number_games_textbox.TabIndex = 35;
            this.number_games_textbox.Text = "0";

            // Form1
            this.AutoScaleBaseSize = new System.Drawing.Size(5, 13);
            this.BackColor = System.Drawing.Color.ForestGreen;
            this.ClientSize = new System.Drawing.Size(728, 473);
            this.Controls.Add(this.MainMenuStrip);
            this.Controls.Add(this.number_games_textbox);
            this.Controls.Add(this.label1);
            this.Controls.Add(this.nonewins_textbox);
            this.Controls.Add(this.none_wins_label);
            this.Controls.Add(this.card11);
            this.Controls.Add(this.bonus_card4);
            this.Controls.Add(this.bonus_card2);
            this.Controls.Add(this.bonus_card3);
            this.Controls.Add(this.bonus_card1);
            this.Controls.Add(this.card1);
            this.Controls.Add(this.card10);
            this.Controls.Add(this.card9);
            this.Controls.Add(this.card8);
            this.Controls.Add(this.card5);
            this.Controls.Add(this.card4);
            this.Controls.Add(this.card6);
            this.Controls.Add(this.card7);
            this.Controls.Add(this.card3);
            this.Controls.Add(this.card2);
            this.Controls.Add(this.card_drawn);
            this.Controls.Add(this.main_statusbar);
            this.Controls.Add(this.stay_button);
            this.Controls.Add(this.hit_button);
            this.Controls.Add(this.PlayerScoreLabel);
            this.Controls.Add(this.ComputerScoreLabel);
            this.Controls.Add(this.computerscoreTextbox);
            this.Controls.Add(this.playerscoreTextbox);
            this.Controls.Add(this.ComputerWinLabel);
            this.Controls.Add(this.PlayerWinLabel);
            this.Controls.Add(this.computerwinTextbox);
            this.Controls.Add(this.playerwinTextbox);
            this.Controls.Add(this.CardCountLabel);
            this.Controls.Add(this.cardcount_textbox);
            this.Controls.Add(this.handTextbox);
            this.Icon = new Icon(Path.Combine(AppContext.BaseDirectory, "blackjack.ico"));
            this.Name = "Form1";
            this.Text = "Blackjack";
            this.Load += new System.EventHandler(this.Form1_Load);

            ((System.ComponentModel.ISupportInitialize)(this.card_drawn)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.card1)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.card2)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.card3)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.card4)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.card5)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.card6)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.card7)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.card8)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.card9)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.card10)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.card11)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.bonus_card1)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.bonus_card2)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.bonus_card3)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.bonus_card4)).EndInit();
            this.ResumeLayout(false);
            this.PerformLayout();
        }

        private void DisposePictureBoxes()
        {
            card_drawn?.Dispose();
            card1?.Dispose();
            card2?.Dispose();
            card3?.Dispose();
            card4?.Dispose();
            card5?.Dispose();
            card6?.Dispose();
            card7?.Dispose();
            card8?.Dispose();
            card9?.Dispose();
            card10?.Dispose();
            card11?.Dispose();
            bonus_card1?.Dispose();
            bonus_card2?.Dispose();
            bonus_card3?.Dispose();
            bonus_card4?.Dispose();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                DisposePictureBoxes();
                components?.Dispose();
            }
            base.Dispose(disposing);
        }

        private void Form1_Load(object sender, EventArgs e)
        {
            LoadCardImages();
            RenderFromGame();
        }

        // Renders every control from the current engine state. Called once at
        // load and after every game action, so the UI stays a thin shell over
        // the BlackjackGame engine.
        private void RenderFromGame()
        {
            playerscoreTextbox.Text = game.PlayerScore.ToString();
            playerwinTextbox.Text = game.PlayerWins.ToString();
            computerscoreTextbox.Text = game.ComputerScore.ToString();
            computerwinTextbox.Text = game.ComputerWins.ToString();
            nonewins_textbox.Text = game.NoneWins.ToString();
            number_games_textbox.Text = game.NumberGames.ToString();
            cardcount_textbox.Text = game.CardCount.ToString();

            statusLabel.Text = game.StatusMessage;
            handTextbox.Text = game.HandText;

            Card? drawn = game.DrawnCard;
            card_drawn.Image = drawn.HasValue
                ? cardlist.Images[slotNames[drawn.Value.Index]]
                : cardlist.Images[cardBackSlotName];

            IReadOnlyList<Card> hand = game.HandCards;
            SetCardImage(card1, hand, 0);
            SetCardImage(card2, hand, 1);
            SetCardImage(card3, hand, 2);
            SetCardImage(card4, hand, 3);
            SetCardImage(card5, hand, 4);
            SetCardImage(card6, hand, 5);
            SetCardImage(card7, hand, 6);
            SetCardImage(card8, hand, 7);
            SetCardImage(card9, hand, 8);
            SetCardImage(card10, hand, 9);
            SetCardImage(card11, hand, 10);

            IReadOnlyList<Card?> bonuses = game.BonusCards;
            SetBonusImage(bonus_card1, bonuses, 0);
            SetBonusImage(bonus_card2, bonuses, 1);
            SetBonusImage(bonus_card3, bonuses, 2);
            SetBonusImage(bonus_card4, bonuses, 3);
        }

        private void SetCardImage(PictureBox box, IReadOnlyList<Card> hand, int i)
        {
            box.Image = (i < hand.Count)
                ? cardlist.Images[slotNames[hand[i].Index]]
                : null;
        }

        private void SetBonusImage(PictureBox box, IReadOnlyList<Card?> bonuses, int i)
        {
            Card? bonus = bonuses[i];
            if (bonus.HasValue)
            {
                box.Show();
                box.Image = cardlist.Images[slotNames[bonus.Value.Index]];
            }
            else
            {
                box.Hide();
                box.Image = null;
            }
        }

        private void hit_button_Click(object sender, EventArgs e)
        {
            game.Hit();
            RenderFromGame();
        }

        private void menuItem3_Click(object sender, EventArgs e)
        {
            var x = MessageBox.Show("Exit Blackjack ?", "", MessageBoxButtons.YesNo);

            if (x == DialogResult.Yes)
            {
                game.SaveGame();
                Application.Exit();
            }
        }

        private void stay_button_Click(object sender, EventArgs e)
        {
            game.Stay();
            RenderFromGame();
        }

        private void NewGame_item_Click(object sender, EventArgs e)
        {
            game.NewGame();
            RenderFromGame();
        }

        private void menuItem3_Click_1(object sender, EventArgs e)
        {
            AboutBox about = new AboutBox();
            about.Show();
        }

        private void undo_item_Click(object sender, EventArgs e)
        {
            game.Undo();
            RenderFromGame();
        }

        private void bonus_card1_Click(object sender, EventArgs e)
        {
            game.ClaimBonus(0);
            RenderFromGame();
        }

        private void bonus_card2_Click(object sender, EventArgs e)
        {
            game.ClaimBonus(1);
            RenderFromGame();
        }

        private void bonus_card3_Click(object sender, EventArgs e)
        {
            game.ClaimBonus(2);
            RenderFromGame();
        }

        private void bonus_card4_Click(object sender, EventArgs e)
        {
            game.ClaimBonus(3);
            RenderFromGame();
        }

        private void highscore_menu_Click(object sender, EventArgs e)
        {
            HighScoreForm score_table = new HighScoreForm();
            score_table.Show();
        }

        private void LoadCardImages()
        {
            cardlist.ImageSize = new Size(71, 96);
            cardlist.ColorDepth = ColorDepth.Depth24Bit;

            slotNames = nac.CardImage.Card.GetSlotNames();
            cardBackSlotName = nac.CardImage.Card.BackSlotName;

            for (int slot = 0; slot < slotNames.Count; slot++)
            {
                string slotName = slotNames[slot];
                cardlist.Images.Add(nac.CardImage.Card.GetImage(slotName));
                cardlist.Images.SetKeyName(slot, slotName);
            }
        }


        private System.ComponentModel.Container components;
        private ToolStripMenuItem gameMenu;
        private ToolStripMenuItem newGameItem;
        private ToolStripMenuItem undoItem;
        private ToolStripMenuItem highscoreMenu;
        private ToolStripMenuItem exitItem;
        private ToolStripMenuItem helpMenu;
        private ToolStripMenuItem aboutItem;
        private Label handTextbox;
        private Label playerwinTextbox;
        private Label computerwinTextbox;
        private Label PlayerWinLabel;
        private Label ComputerWinLabel;
        private Label playerscoreTextbox;
        private Label computerscoreTextbox;
        private Label ComputerScoreLabel;
        private Label PlayerScoreLabel;
        private Button hit_button;
        private Button stay_button;
        private StatusStrip main_statusbar;
        private ToolStripStatusLabel statusLabel;
        private PictureBox card_drawn;
        private PictureBox card1;
        private PictureBox card2;
        private PictureBox card3;
        private PictureBox card4;
        private PictureBox card5;
        private PictureBox card6;
        private PictureBox card7;
        private PictureBox card8;
        private PictureBox card9;
        private PictureBox card10;
        private PictureBox card11;
        private PictureBox bonus_card1;
        private PictureBox bonus_card2;
        private PictureBox bonus_card3;
        private PictureBox bonus_card4;
        private Label CardCountLabel;
        private Label cardcount_textbox;
        private Label none_wins_label;
        private Label nonewins_textbox;
        private Label label1;
        private Label number_games_textbox;
    }
}
