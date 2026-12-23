#pragma once
#include "about_box.h" // needed for this class to access the about_box class
#include "high_score.h" // class needed so that it can be accessed here


#include <ctime> // date and time functions



enum player_type_identifier
{
	PC = 0, COMPUTER
};


namespace blackjack
{
	using namespace System;
	using namespace System::ComponentModel;
	using namespace System::Collections;
	using namespace System::Windows::Forms;
	using namespace System::Data;
	using namespace System::Drawing;

	/// <summary> 
	/// Summary for Form1
	///
	/// WARNING: If you change the name of this class, you will need to change the 
	///          'Resource File Name' property for the managed resource compiler tool 
	///          associated with all .resx files this class depends on.  Otherwise,
	///          the designers will not be able to interact properly with localized
	///          resources associated with this form.
    /// </summary>
	public ref class Form1 : public System::Windows::Forms::Form
	{
	public:
		Form1(void) // constructor (where members are initialized)
		{
			// The shared engine (nac.CardGame.Blackjack) holds all game state
			// and shuffles the deck in its constructor, so this UI never
			// touches deck plumbing itself.
			game = gcnew nac::CardGame::Blackjack::BlackjackGame();
			InitializeComponent();
		}

       ~Form1(void) // Destructor (where memory is released)
		{
		 if (components) delete components;
		}

	// The shared blackjack engine. Every game action is a call into it and
	// RenderFromGame() pushes its state to the controls - the same thin-shell
	// pattern as the C# WinForms and Avalonia ports.
	nac::CardGame::Blackjack::BlackjackGame^ game;

    private: System::Windows::Forms::MainMenu^  MainMenu;
	private: System::Windows::Forms::MenuItem^  NewGame_item;
	private: System::Windows::Forms::MenuItem^  menuItem2;
	private: System::Windows::Forms::StatusStrip^  main_statusbar;
	private: System::Windows::Forms::ToolStripStatusLabel^  statusLabel;
	private: System::Windows::Forms::PictureBox^  card_drawn;
	private: System::Windows::Forms::ImageList^  cardlist;
	private: System::Windows::Forms::PictureBox^  card2;
	private: System::Windows::Forms::PictureBox^  card3;
	private: System::Windows::Forms::PictureBox^  card7;
	private: System::Windows::Forms::PictureBox^  card6;
	private: System::Windows::Forms::PictureBox^  card4;
	private: System::Windows::Forms::PictureBox^  card5;
	private: System::Windows::Forms::PictureBox^  card8;
	private: System::Windows::Forms::PictureBox^  card9;
	private: System::Windows::Forms::PictureBox^  card10;
	private: System::Windows::Forms::PictureBox^  card1;
	private: System::Windows::Forms::Label^  CardCountLabel;
	private: System::Windows::Forms::Label^  cardcount_textbox;
	private: System::Windows::Forms::MenuItem^  undo_item;
	private: System::Windows::Forms::MenuItem^  about_item;
	private: System::Windows::Forms::PictureBox^  bonus_card1;
	private: System::Windows::Forms::PictureBox^  bonus_card3;
	private: System::Windows::Forms::PictureBox^  bonus_card2;
	private: System::Windows::Forms::PictureBox^  bonus_card4;
	private: System::Windows::Forms::PictureBox^  card11;
	private: System::Windows::Forms::Label^  none_wins_label;
	private: System::Windows::Forms::Label^  nonewins_textbox;
	private: System::Windows::Forms::MenuItem^  highscore_menu;
	private: System::Windows::Forms::Label^  label1;
	private: System::Windows::Forms::Label^  number_games_textbox;
	private: System::Windows::Forms::MenuItem^  Exit_item;


	private: System::ComponentModel::ComponentResourceManager^ resources;


protected:
		// Designer cleanup moved to destructor

    private: System::Windows::Forms::MenuItem^  menuItem1;


    private: System::Windows::Forms::Label^  hand_textbox;




    private: System::Windows::Forms::Label^  playerwin_textbox;
	private: System::Windows::Forms::Label^  computerwin_textbox;
	private: System::Windows::Forms::Label^  PlayerWinLabel;
	private: System::Windows::Forms::Label^  ComputerWinLabel;
	private: System::Windows::Forms::Label^  playerscore_textbox;
	private: System::Windows::Forms::Label^  computerscore_textbox;
	private: System::Windows::Forms::Label^  ComputerScoreLabel;
	private: System::Windows::Forms::Label^  PlayerScoreLabel;
	private: System::Windows::Forms::Button^  hit_button;
	private: System::Windows::Forms::Button^  stay_button;
	private: System::ComponentModel::IContainer^  components;
	
	// Pushes the ENTIRE engine state into the controls. Called once at Load
	// (the initial screen) and after every game action, so the UI is a pure
	// function of the engine state.
	void RenderFromGame()
	{
		// Stats block.
		playerscore_textbox->Text = game->PlayerScore.ToString();
		playerwin_textbox->Text = game->PlayerWins.ToString();
		computerscore_textbox->Text = game->ComputerScore.ToString();
		computerwin_textbox->Text = game->ComputerWins.ToString();
		nonewins_textbox->Text = game->NoneWins.ToString();
		number_games_textbox->Text = game->NumberGames.ToString();
		cardcount_textbox->Text = game->CardCount.ToString();

		// Status bar + hand list.
		statusLabel->Text = game->StatusMessage;
		hand_textbox->Text = game->HandText;

		cli::array<String^>^ slotNames = nac::CardImage::Card::GetSlotNames();

		// The most recently drawn card; null -> the card back.
		Nullable<nac::CardGame::Card> drawn = game->DrawnCard;
		if (drawn.HasValue)
			card_drawn->Image = cardlist->Images[ slotNames[ drawn.Value.Index ] ];
		else
			card_drawn->Image = cardlist->Images[ gcnew String( nac::CardImage::Card::BackSlotName ) ];

		// Hand row: card1..card11. Slots beyond the dealt cards are cleared.
		System::Collections::Generic::IReadOnlyList<nac::CardGame::Card>^ hand = game->HandCards;
		cli::array<System::Windows::Forms::PictureBox^>^ handSlots =
			{ card1, card2, card3, card4, card5, card6, card7, card8, card9, card10, card11 };
		for (int i = 0; i < 11; i++)
		{
			if (i < hand->Count)
				handSlots[i]->Image = cardlist->Images[ slotNames[ hand[i].Index ] ];
			else
				handSlots[i]->Image = nullptr;
		}

		// Bonus row: a slot the engine is not offering is null.
		System::Collections::Generic::IReadOnlyList<Nullable<nac::CardGame::Card>>^ bonuses = game->BonusCards;
		cli::array<System::Windows::Forms::PictureBox^>^ bonusSlots =
			{ bonus_card1, bonus_card2, bonus_card3, bonus_card4 };
		for (int i = 0; i < 4; i++)
		{
			Nullable<nac::CardGame::Card> b = bonuses[i];
			if (b.HasValue)
			{
				bonusSlots[i]->Show();
				bonusSlots[i]->Image = cardlist->Images[ slotNames[ b.Value.Index ] ];
			}
			else
			{
				bonusSlots[i]->Hide();
				bonusSlots[i]->Image = nullptr;
			}
		}
	}
  
	



		private:
		/// <summary>
		/// Required designer variable.
		/// </summary>

        /// <summary>
		/// Required method for Designer support - do not modify
		/// the contents of this method with the code editor.
		/// </summary>
		void InitializeComponent(void)
		{
            this->components = gcnew System::ComponentModel::Container();
			this->resources = gcnew System::ComponentModel::ComponentResourceManager(Form1::typeid);
			this->MainMenu = gcnew System::Windows::Forms::MainMenu(this->components);
			this->menuItem1 = gcnew System::Windows::Forms::MenuItem();
			this->NewGame_item = gcnew System::Windows::Forms::MenuItem();
			this->undo_item = gcnew System::Windows::Forms::MenuItem();
			this->highscore_menu = gcnew System::Windows::Forms::MenuItem();
			this->Exit_item = gcnew System::Windows::Forms::MenuItem();
			this->menuItem2 = gcnew System::Windows::Forms::MenuItem();
			this->about_item = gcnew System::Windows::Forms::MenuItem();
			this->hand_textbox = gcnew System::Windows::Forms::Label();
			this->playerwin_textbox = gcnew System::Windows::Forms::Label();
			this->computerwin_textbox = gcnew System::Windows::Forms::Label();
			this->PlayerWinLabel = gcnew System::Windows::Forms::Label();
			this->ComputerWinLabel = gcnew System::Windows::Forms::Label();
			this->playerscore_textbox = gcnew System::Windows::Forms::Label();
			this->computerscore_textbox = gcnew System::Windows::Forms::Label();
			this->ComputerScoreLabel = gcnew System::Windows::Forms::Label();
			this->PlayerScoreLabel = gcnew System::Windows::Forms::Label();
			this->hit_button = gcnew System::Windows::Forms::Button();
			this->stay_button = gcnew System::Windows::Forms::Button();
			this->main_statusbar = gcnew System::Windows::Forms::StatusStrip();
			this->statusLabel = gcnew System::Windows::Forms::ToolStripStatusLabel();
			this->card_drawn = gcnew System::Windows::Forms::PictureBox();
			this->cardlist = gcnew System::Windows::Forms::ImageList(this->components);
			this->card2 = gcnew System::Windows::Forms::PictureBox();
			this->card3 = gcnew System::Windows::Forms::PictureBox();
			this->card7 = gcnew System::Windows::Forms::PictureBox();
			this->card6 = gcnew System::Windows::Forms::PictureBox();
			this->card4 = gcnew System::Windows::Forms::PictureBox();
			this->card5 = gcnew System::Windows::Forms::PictureBox();
			this->card8 = gcnew System::Windows::Forms::PictureBox();
			this->card9 = gcnew System::Windows::Forms::PictureBox();
			this->card10 = gcnew System::Windows::Forms::PictureBox();
			this->card1 = gcnew System::Windows::Forms::PictureBox();
			this->CardCountLabel = gcnew System::Windows::Forms::Label();
			this->cardcount_textbox = gcnew System::Windows::Forms::Label();
			this->bonus_card1 = gcnew System::Windows::Forms::PictureBox();
			this->bonus_card3 = gcnew System::Windows::Forms::PictureBox();
			this->bonus_card2 = gcnew System::Windows::Forms::PictureBox();
			this->bonus_card4 = gcnew System::Windows::Forms::PictureBox();
			this->card11 = gcnew System::Windows::Forms::PictureBox();
			this->none_wins_label = gcnew System::Windows::Forms::Label();
			this->nonewins_textbox = gcnew System::Windows::Forms::Label();
			this->label1 = gcnew System::Windows::Forms::Label();
			this->number_games_textbox = gcnew System::Windows::Forms::Label();
			safe_cast<System::ComponentModel::ISupportInitialize^>(this->card_drawn)->BeginInit();
			safe_cast<System::ComponentModel::ISupportInitialize^>(this->card2)->BeginInit();
			safe_cast<System::ComponentModel::ISupportInitialize^>(this->card3)->BeginInit();
			safe_cast<System::ComponentModel::ISupportInitialize^>(this->card7)->BeginInit();
			safe_cast<System::ComponentModel::ISupportInitialize^>(this->card6)->BeginInit();
			safe_cast<System::ComponentModel::ISupportInitialize^>(this->card4)->BeginInit();
			safe_cast<System::ComponentModel::ISupportInitialize^>(this->card5)->BeginInit();
			safe_cast<System::ComponentModel::ISupportInitialize^>(this->card8)->BeginInit();
			safe_cast<System::ComponentModel::ISupportInitialize^>(this->card9)->BeginInit();
			safe_cast<System::ComponentModel::ISupportInitialize^>(this->card10)->BeginInit();
			safe_cast<System::ComponentModel::ISupportInitialize^>(this->card1)->BeginInit();
			safe_cast<System::ComponentModel::ISupportInitialize^>(this->bonus_card1)->BeginInit();
			safe_cast<System::ComponentModel::ISupportInitialize^>(this->bonus_card3)->BeginInit();
			safe_cast<System::ComponentModel::ISupportInitialize^>(this->bonus_card2)->BeginInit();
			safe_cast<System::ComponentModel::ISupportInitialize^>(this->bonus_card4)->BeginInit();
			safe_cast<System::ComponentModel::ISupportInitialize^>(this->card11)->BeginInit();
			this->SuspendLayout();
			// 
			// MainMenu
			// 
            cli::array<System::Windows::Forms::MenuItem^>^ __mcTemp__1 = gcnew cli::array<System::Windows::Forms::MenuItem^>(2);
			__mcTemp__1[0] = this->menuItem1;
			__mcTemp__1[1] = this->menuItem2;
			this->MainMenu->MenuItems->AddRange(__mcTemp__1);
			// 
			// menuItem1
			// 
			this->menuItem1->Index = 0;
            cli::array<System::Windows::Forms::MenuItem^>^ __mcTemp__2 = gcnew cli::array<System::Windows::Forms::MenuItem^>(4);
			__mcTemp__2[0] = this->NewGame_item;
			__mcTemp__2[1] = this->undo_item;
			__mcTemp__2[2] = this->highscore_menu;
			__mcTemp__2[3] = this->Exit_item;
			this->menuItem1->MenuItems->AddRange(__mcTemp__2);
			this->menuItem1->Text = L"Game";
			// 
			// NewGame_item
			// 
			this->NewGame_item->Index = 0;
			this->NewGame_item->Shortcut = System::Windows::Forms::Shortcut::CtrlN;
            this->NewGame_item->Text = L"New Game";
			this->NewGame_item->Click += gcnew System::EventHandler(this, &Form1::NewGame_item_Click);
			// 
			// undo_item
			// 
			this->undo_item->Index = 1;
			this->undo_item->Shortcut = System::Windows::Forms::Shortcut::CtrlU;
            this->undo_item->Text = L"Undo";
			this->undo_item->Click += gcnew System::EventHandler(this, &Form1::undo_item_Click);
			// 
			// highscore_menu
			// 
			this->highscore_menu->Index = 2;
            this->highscore_menu->Text = L"High Score List";
			this->highscore_menu->Click += gcnew System::EventHandler(this, &Form1::highscore_menu_Click);
			// 
			// Exit_item
			// 
			this->Exit_item->Index = 3;
			this->Exit_item->Shortcut = System::Windows::Forms::Shortcut::CtrlE;
            this->Exit_item->Text = L"Exit";
			this->Exit_item->Click += gcnew System::EventHandler(this, &Form1::menuItem3_Click);
			// 
			// menuItem2
			// 
			this->menuItem2->Index = 1;
            cli::array<System::Windows::Forms::MenuItem^>^ __mcTemp__3 = gcnew cli::array<System::Windows::Forms::MenuItem^>(1);
			__mcTemp__3[0] = this->about_item;
			this->menuItem2->MenuItems->AddRange(__mcTemp__3);
			this->menuItem2->Text = L"Help";
			// 
			// about_item
			// 
			this->about_item->Index = 0;
            this->about_item->Text = L"About";
			this->about_item->Click += gcnew System::EventHandler(this, &Form1::menuItem3_Click_1);
			// 
			// hand_textbox
			// 
			this->hand_textbox->BackColor = System::Drawing::Color::Transparent;
			this->hand_textbox->ForeColor = System::Drawing::SystemColors::ControlText;
			this->hand_textbox->Location = System::Drawing::Point(528, 16);
            this->hand_textbox->Name = L"hand_textbox";
			this->hand_textbox->Size = System::Drawing::Size(192, 88);
			this->hand_textbox->TabIndex = 0;
            this->hand_textbox->Text = L"0";
			// 
			// playerwin_textbox
			// 
			this->playerwin_textbox->BackColor = System::Drawing::Color::Transparent;
			this->playerwin_textbox->ForeColor = System::Drawing::Color::Black;
			this->playerwin_textbox->Location = System::Drawing::Point(371, 65);
            this->playerwin_textbox->Name = L"playerwin_textbox";
			this->playerwin_textbox->Size = System::Drawing::Size(116, 28);
			this->playerwin_textbox->TabIndex = 4;
            this->playerwin_textbox->Text = L"0";
			// 
			// computerwin_textbox
			// 
			this->computerwin_textbox->BackColor = System::Drawing::Color::Transparent;
			this->computerwin_textbox->ForeColor = System::Drawing::SystemColors::ControlText;
			this->computerwin_textbox->Location = System::Drawing::Point(371, 20);
            this->computerwin_textbox->Name = L"computerwin_textbox";
			this->computerwin_textbox->Size = System::Drawing::Size(116, 28);
			this->computerwin_textbox->TabIndex = 5;
            this->computerwin_textbox->Text = L"0";
			// 
			// PlayerWinLabel
			// 
			this->PlayerWinLabel->FlatStyle = System::Windows::Forms::FlatStyle::Popup;
            this->PlayerWinLabel->Font = (gcnew System::Drawing::Font(L"Arial Black", 8.25F, System::Drawing::FontStyle::Regular, System::Drawing::GraphicsUnit::Point, 
				(System::Byte)0));
			this->PlayerWinLabel->Location = System::Drawing::Point(280, 56);
			this->PlayerWinLabel->Name = L"PlayerWinLabel";
			this->PlayerWinLabel->Size = System::Drawing::Size(72, 36);
			this->PlayerWinLabel->TabIndex = 6;
			this->PlayerWinLabel->Text = L"Player Wins";
			// 
			// ComputerWinLabel
			// 
			this->ComputerWinLabel->FlatStyle = System::Windows::Forms::FlatStyle::Popup;
            this->ComputerWinLabel->Font = (gcnew System::Drawing::Font(L"Arial Black", 8.25F, System::Drawing::FontStyle::Regular, System::Drawing::GraphicsUnit::Point, 
				(System::Byte)0));
			this->ComputerWinLabel->Location = System::Drawing::Point(280, 15);
			this->ComputerWinLabel->Name = L"ComputerWinLabel";
			this->ComputerWinLabel->Size = System::Drawing::Size(72, 32);
			this->ComputerWinLabel->TabIndex = 7;
			this->ComputerWinLabel->Text = L"Computer Wins";
			// 
			// playerscore_textbox
			// 
			this->playerscore_textbox->BackColor = System::Drawing::Color::Transparent;
			this->playerscore_textbox->ForeColor = System::Drawing::SystemColors::ControlText;
			this->playerscore_textbox->Location = System::Drawing::Point(120, 65);
            this->playerscore_textbox->Name = L"playerscore_textbox";
			this->playerscore_textbox->Size = System::Drawing::Size(116, 28);
			this->playerscore_textbox->TabIndex = 8;
            this->playerscore_textbox->Text = L"0";
			// 
			// computerscore_textbox
			// 
			this->computerscore_textbox->BackColor = System::Drawing::Color::Transparent;
			this->computerscore_textbox->ForeColor = System::Drawing::SystemColors::ControlText;
			this->computerscore_textbox->Location = System::Drawing::Point(120, 20);
            this->computerscore_textbox->Name = L"computerscore_textbox";
			this->computerscore_textbox->Size = System::Drawing::Size(116, 28);
			this->computerscore_textbox->TabIndex = 9;
            this->computerscore_textbox->Text = L"0";
			// 
			// ComputerScoreLabel
			// 
			this->ComputerScoreLabel->FlatStyle = System::Windows::Forms::FlatStyle::Popup;
            this->ComputerScoreLabel->Font = (gcnew System::Drawing::Font(L"Arial Black", 8.25F, System::Drawing::FontStyle::Regular, System::Drawing::GraphicsUnit::Point, 
				(System::Byte)0));
			this->ComputerScoreLabel->Location = System::Drawing::Point(16, 15);
			this->ComputerScoreLabel->Name = L"ComputerScoreLabel";
			this->ComputerScoreLabel->Size = System::Drawing::Size(72, 40);
			this->ComputerScoreLabel->TabIndex = 10;
			this->ComputerScoreLabel->Text = L"Computer Score";
			// 
			// PlayerScoreLabel
			// 
			this->PlayerScoreLabel->FlatStyle = System::Windows::Forms::FlatStyle::Popup;
            this->PlayerScoreLabel->Font = (gcnew System::Drawing::Font(L"Arial Black", 8.25F, System::Drawing::FontStyle::Regular, System::Drawing::GraphicsUnit::Point, 
				(System::Byte)0));
			this->PlayerScoreLabel->Location = System::Drawing::Point(16, 64);
			this->PlayerScoreLabel->Name = L"PlayerScoreLabel";
			this->PlayerScoreLabel->Size = System::Drawing::Size(72, 40);
			this->PlayerScoreLabel->TabIndex = 11;
			this->PlayerScoreLabel->Text = L"Player Score";
			// 
			// hit_button
			// 
			this->hit_button->FlatStyle = System::Windows::Forms::FlatStyle::Flat;
            this->hit_button->Font = (gcnew System::Drawing::Font(L"Arial Black", 14.25F, System::Drawing::FontStyle::Bold, System::Drawing::GraphicsUnit::Point, 
				(System::Byte)0));
			this->hit_button->Location = System::Drawing::Point(296, 376);
            this->hit_button->Name = L"hit_button";
			this->hit_button->Size = System::Drawing::Size(104, 40);
			this->hit_button->TabIndex = 12;
            this->hit_button->Text = L"Hit";
			this->hit_button->Click += gcnew System::EventHandler(this, &Form1::hit_button_Click);
			// 
			// stay_button
			// 
			this->stay_button->FlatStyle = System::Windows::Forms::FlatStyle::Flat;
            this->stay_button->Font = (gcnew System::Drawing::Font(L"Arial Black", 14.25F, System::Drawing::FontStyle::Bold, System::Drawing::GraphicsUnit::Point, 
				(System::Byte)0));
			this->stay_button->Location = System::Drawing::Point(416, 376);
            this->stay_button->Name = L"stay_button";
			this->stay_button->Size = System::Drawing::Size(104, 40);
			this->stay_button->TabIndex = 13;
            this->stay_button->Text = L"Stay";
			this->stay_button->Click += gcnew System::EventHandler(this, &Form1::stay_button_Click);
			// 
			// main_statusbar
			// 
			this->main_statusbar->Items->Add(this->statusLabel);
			this->main_statusbar->Location = System::Drawing::Point(0, 427);
            this->main_statusbar->Name = L"main_statusbar";
			this->main_statusbar->Size = System::Drawing::Size(728, 22);
			this->main_statusbar->TabIndex = 14;
			this->main_statusbar->BackColor = System::Drawing::Color::Black;
			// 
			// statusLabel
			// 
			this->statusLabel->Name = L"statusLabel";
			this->statusLabel->Size = System::Drawing::Size(713, 17);
			this->statusLabel->Spring = true;
			this->statusLabel->Text = L"";
			// Make the status message stand out: bold red on black.
			this->statusLabel->BackColor = System::Drawing::Color::Black;
			this->statusLabel->ForeColor = System::Drawing::Color::Red;
			this->statusLabel->Font = gcnew System::Drawing::Font(this->Font, System::Drawing::FontStyle::Bold);
			// 
			// card_drawn
			// 
			this->card_drawn->Location = System::Drawing::Point(16, 160);
            this->card_drawn->Name = L"card_drawn";
			this->card_drawn->Size = System::Drawing::Size(71, 96);
			this->card_drawn->TabIndex = 15;
			this->card_drawn->TabStop = false;
			// 
			// cardlist
			// 
            this->cardlist = LoadCardsImageListFromCardFiles();
			this->cardlist->TransparentColor = System::Drawing::Color::Transparent;
			// 
			// card2
			// 
			this->card2->Location = System::Drawing::Point(176, 160);
            this->card2->Name = L"card2";
			this->card2->Size = System::Drawing::Size(71, 96);
			this->card2->TabIndex = 17;
			this->card2->TabStop = false;
			// 
			// card3
			// 
			this->card3->Location = System::Drawing::Point(256, 160);
            this->card3->Name = L"card3";
			this->card3->Size = System::Drawing::Size(71, 96);
			this->card3->TabIndex = 18;
			this->card3->TabStop = false;
			// 
			// card7
			// 
			this->card7->Location = System::Drawing::Point(96, 264);
            this->card7->Name = L"card7";
			this->card7->Size = System::Drawing::Size(71, 96);
			this->card7->TabIndex = 19;
			this->card7->TabStop = false;
			// 
			// card6
			// 
			this->card6->Location = System::Drawing::Point(16, 264);
            this->card6->Name = L"card6";
			this->card6->Size = System::Drawing::Size(71, 96);
			this->card6->TabIndex = 20;
			this->card6->TabStop = false;
			// 
			// card4
			// 
			this->card4->Location = System::Drawing::Point(336, 160);
            this->card4->Name = L"card4";
			this->card4->Size = System::Drawing::Size(71, 96);
			this->card4->TabIndex = 21;
			this->card4->TabStop = false;
			// 
			// card5
			// 
			this->card5->Location = System::Drawing::Point(416, 160);
            this->card5->Name = L"card5";
			this->card5->Size = System::Drawing::Size(71, 96);
			this->card5->TabIndex = 22;
			this->card5->TabStop = false;
			// 
			// card8
			// 
			this->card8->Location = System::Drawing::Point(176, 264);
            this->card8->Name = L"card8";
			this->card8->Size = System::Drawing::Size(71, 96);
			this->card8->TabIndex = 23;
			this->card8->TabStop = false;
			// 
			// card9
			// 
			this->card9->Location = System::Drawing::Point(256, 264);
            this->card9->Name = L"card9";
			this->card9->Size = System::Drawing::Size(71, 96);
			this->card9->TabIndex = 24;
			this->card9->TabStop = false;
			// 
			// card10
			// 
			this->card10->Location = System::Drawing::Point(336, 264);
            this->card10->Name = L"card10";
			this->card10->Size = System::Drawing::Size(71, 96);
			this->card10->TabIndex = 25;
			this->card10->TabStop = false;
			// 
			// card1
			// 
			this->card1->Location = System::Drawing::Point(96, 160);
            this->card1->Name = L"card1";
			this->card1->Size = System::Drawing::Size(71, 96);
			this->card1->TabIndex = 26;
			this->card1->TabStop = false;
			// 
			// CardCountLabel
			// 
			this->CardCountLabel->BackColor = System::Drawing::Color::ForestGreen;
			this->CardCountLabel->FlatStyle = System::Windows::Forms::FlatStyle::Popup;
            this->CardCountLabel->Font = (gcnew System::Drawing::Font(L"Arial Black", 8.25F, System::Drawing::FontStyle::Regular, System::Drawing::GraphicsUnit::Point, 
				(System::Byte)0));
			this->CardCountLabel->Location = System::Drawing::Point(16, 120);
			this->CardCountLabel->Name = L"CardCountLabel";
			this->CardCountLabel->Size = System::Drawing::Size(96, 24);
			this->CardCountLabel->TabIndex = 3;
			this->CardCountLabel->Text = L"Card Count";
			// 
			// cardcount_textbox
			// 
			this->cardcount_textbox->BackColor = System::Drawing::Color::Transparent;
			this->cardcount_textbox->ForeColor = System::Drawing::SystemColors::ControlText;
			this->cardcount_textbox->Location = System::Drawing::Point(120, 112);
            this->cardcount_textbox->Name = L"cardcount_textbox";
			this->cardcount_textbox->Size = System::Drawing::Size(116, 28);
			this->cardcount_textbox->TabIndex = 2;
            this->cardcount_textbox->Text = L"0";
			// 
			// bonus_card1
			// 
			this->bonus_card1->Location = System::Drawing::Point(560, 160);
            this->bonus_card1->Name = L"bonus_card1";
			this->bonus_card1->Size = System::Drawing::Size(71, 96);
			this->bonus_card1->TabIndex = 27;
			this->bonus_card1->TabStop = false;
            this->bonus_card1->Click += gcnew System::EventHandler(this, &Form1::bonus_card1_Click);
			// 
			// bonus_card3
			// 
			this->bonus_card3->Location = System::Drawing::Point(560, 264);
            this->bonus_card3->Name = L"bonus_card3";
			this->bonus_card3->Size = System::Drawing::Size(71, 96);
			this->bonus_card3->TabIndex = 28;
			this->bonus_card3->TabStop = false;
            this->bonus_card3->Click += gcnew System::EventHandler(this, &Form1::bonus_card3_Click);
			// 
			// bonus_card2
			// 
			this->bonus_card2->Location = System::Drawing::Point(640, 160);
            this->bonus_card2->Name = L"bonus_card2";
			this->bonus_card2->Size = System::Drawing::Size(71, 96);
			this->bonus_card2->TabIndex = 29;
			this->bonus_card2->TabStop = false;
            this->bonus_card2->Click += gcnew System::EventHandler(this, &Form1::bonus_card2_Click);
			// 
			// bonus_card4
			// 
			this->bonus_card4->Location = System::Drawing::Point(640, 264);
            this->bonus_card4->Name = L"bonus_card4";
			this->bonus_card4->Size = System::Drawing::Size(71, 96);
			this->bonus_card4->TabIndex = 30;
			this->bonus_card4->TabStop = false;
            this->bonus_card4->Click += gcnew System::EventHandler(this, &Form1::bonus_card4_Click);
			// 
			// card11
			// 
			this->card11->Location = System::Drawing::Point(416, 264);
            this->card11->Name = L"card11";
			this->card11->Size = System::Drawing::Size(71, 96);
			this->card11->TabIndex = 31;
			this->card11->TabStop = false;
			// 
			// none_wins_label
			// 
			this->none_wins_label->FlatStyle = System::Windows::Forms::FlatStyle::Popup;
            this->none_wins_label->Font = (gcnew System::Drawing::Font(L"Arial Black", 8.25F, System::Drawing::FontStyle::Regular, System::Drawing::GraphicsUnit::Point, 
				(System::Byte)0));
			this->none_wins_label->Location = System::Drawing::Point(280, 104);
			this->none_wins_label->Name = L"none_wins_label";
			this->none_wins_label->Size = System::Drawing::Size(72, 40);
			this->none_wins_label->TabIndex = 32;
			this->none_wins_label->Text = L"None       Wins";
			// 
			// nonewins_textbox
			// 
			this->nonewins_textbox->BackColor = System::Drawing::Color::Transparent;
			this->nonewins_textbox->ForeColor = System::Drawing::SystemColors::ControlText;
			this->nonewins_textbox->Location = System::Drawing::Point(371, 112);
            this->nonewins_textbox->Name = L"nonewins_textbox";
			this->nonewins_textbox->Size = System::Drawing::Size(116, 28);
			this->nonewins_textbox->TabIndex = 33;
            this->nonewins_textbox->Text = L"0";
			// 
			// label1
			// 
			this->label1->FlatStyle = System::Windows::Forms::FlatStyle::Popup;
            this->label1->Font = (gcnew System::Drawing::Font(L"Arial Black", 8.25F, System::Drawing::FontStyle::Regular, System::Drawing::GraphicsUnit::Point, 
				(System::Byte)0));
			this->label1->Location = System::Drawing::Point(557, 376);
			this->label1->Name = L"label1";
			this->label1->Size = System::Drawing::Size(72, 32);
			this->label1->TabIndex = 34;
			this->label1->Text = L"Number Games";
			// 
			// number_games_textbox
			// 
			this->number_games_textbox->BackColor = System::Drawing::Color::Transparent;
			this->number_games_textbox->ForeColor = System::Drawing::SystemColors::ControlText;
			this->number_games_textbox->Location = System::Drawing::Point(616, 380);
            this->number_games_textbox->Name = L"number_games_textbox";
			this->number_games_textbox->Size = System::Drawing::Size(100, 28);
			this->number_games_textbox->TabIndex = 35;
            this->number_games_textbox->Text = L"0";
			// 
			// Form1
			// 
			this->AutoScaleBaseSize = System::Drawing::Size(5, 13);
			this->BackColor = System::Drawing::Color::ForestGreen;
			this->ClientSize = System::Drawing::Size(728, 449);
			this->Controls->Add(this->number_games_textbox);
			this->Controls->Add(this->label1);
			this->Controls->Add(this->nonewins_textbox);
			this->Controls->Add(this->none_wins_label);
			this->Controls->Add(this->card11);
			this->Controls->Add(this->bonus_card4);
			this->Controls->Add(this->bonus_card2);
			this->Controls->Add(this->bonus_card3);
			this->Controls->Add(this->bonus_card1);
			this->Controls->Add(this->card1);
			this->Controls->Add(this->card10);
			this->Controls->Add(this->card9);
			this->Controls->Add(this->card8);
			this->Controls->Add(this->card5);
			this->Controls->Add(this->card4);
			this->Controls->Add(this->card6);
			this->Controls->Add(this->card7);
			this->Controls->Add(this->card3);
			this->Controls->Add(this->card2);
			this->Controls->Add(this->card_drawn);
			this->Controls->Add(this->main_statusbar);
			this->Controls->Add(this->stay_button);
			this->Controls->Add(this->hit_button);
			this->Controls->Add(this->PlayerScoreLabel);
			this->Controls->Add(this->ComputerScoreLabel);
			this->Controls->Add(this->computerscore_textbox);
			this->Controls->Add(this->playerscore_textbox);
			this->Controls->Add(this->ComputerWinLabel);
			this->Controls->Add(this->PlayerWinLabel);
			this->Controls->Add(this->computerwin_textbox);
			this->Controls->Add(this->playerwin_textbox);
			this->Controls->Add(this->CardCountLabel);
			this->Controls->Add(this->cardcount_textbox);
			this->Controls->Add(this->hand_textbox);
            this->Icon = gcnew System::Drawing::Icon("blackjack.ico");
			this->Menu = this->MainMenu;
			this->Name = L"Form1";
			this->Text = L"Blackjack";
			this->Load += gcnew System::EventHandler(this, &Form1::Form1_Load);
			safe_cast<System::ComponentModel::ISupportInitialize^>(this->card_drawn)->EndInit();
			safe_cast<System::ComponentModel::ISupportInitialize^>(this->card2)->EndInit();
			safe_cast<System::ComponentModel::ISupportInitialize^>(this->card3)->EndInit();
			safe_cast<System::ComponentModel::ISupportInitialize^>(this->card7)->EndInit();
			safe_cast<System::ComponentModel::ISupportInitialize^>(this->card6)->EndInit();
			safe_cast<System::ComponentModel::ISupportInitialize^>(this->card4)->EndInit();
			safe_cast<System::ComponentModel::ISupportInitialize^>(this->card5)->EndInit();
			safe_cast<System::ComponentModel::ISupportInitialize^>(this->card8)->EndInit();
			safe_cast<System::ComponentModel::ISupportInitialize^>(this->card9)->EndInit();
			safe_cast<System::ComponentModel::ISupportInitialize^>(this->card10)->EndInit();
			safe_cast<System::ComponentModel::ISupportInitialize^>(this->card1)->EndInit();
			safe_cast<System::ComponentModel::ISupportInitialize^>(this->bonus_card1)->EndInit();
			safe_cast<System::ComponentModel::ISupportInitialize^>(this->bonus_card3)->EndInit();
			safe_cast<System::ComponentModel::ISupportInitialize^>(this->bonus_card2)->EndInit();
			safe_cast<System::ComponentModel::ISupportInitialize^>(this->bonus_card4)->EndInit();
			safe_cast<System::ComponentModel::ISupportInitialize^>(this->card11)->EndInit();
			this->ResumeLayout(false);

		}	

    private: System::Void Form1_Load(System::Object^  sender, System::EventArgs^  e)
			 {
				 // Render the engine's initial state (the engine constructor
				 // already shuffled the deck).
				 RenderFromGame();
			 }




	System::Windows::Forms::ImageList^ LoadCardsImageListFromCardFiles()
	{
		try
		{
			// Create new ImageList
			System::Windows::Forms::ImageList^ imageList = gcnew System::Windows::Forms::ImageList();
			imageList->ImageSize = System::Drawing::Size(71, 96); // Adjust size as needed
			imageList->TransparentColor = System::Drawing::Color::Transparent;

			cli::array<String^>^ slotNames = nac::CardImage::Card::GetSlotNames();

			for (int i = 0; i < slotNames->Length; i++)
			{
				try
				{
					System::Drawing::Image^ img = nac::CardImage::Card::GetImage( slotNames[i] );
					imageList->Images->Add( img );
					imageList->Images->SetKeyName( i, slotNames[i] );
				}
				catch (System::Exception^ ex)
				{
					// Handle individual image errors but continue loading others
					System::Console::WriteLine("Error loading image " + slotNames[i] + ": " + ex->Message);
				}
			}

			return imageList;
		}
		catch (System::Exception^ ex)
		{
			System::Windows::Forms::MessageBox::Show("Error loading cards: " + ex->Message);
			return nullptr;
		}
	}
           
			 /*
              Function called when the user clicks on the button
			  labeled hit on the main window of the program. All game logic
			  lives in the shared engine; this handler just calls it and
			  re-renders.
			 */
    private: System::Void hit_button_Click(System::Object^  sender, System::EventArgs^  e)
			 {
			  game->Hit();
			  RenderFromGame();
			 }

    // File - Exit menu item: confirm, then persist the match via the engine.
    private: System::Void menuItem3_Click(System::Object^  sender, System::EventArgs^  e)
		 {
           System::Windows::Forms::DialogResult x = MessageBox::Show(L"Exit Blackjack ?", L"", MessageBoxButtons::YesNo);
           if( x == System::Windows::Forms::DialogResult::Yes)
           {
	           game->SaveGame();
			   Application::Exit();
		   }
		 }

    // Stay button: finish the hand, play the computer's turn, decide the winner.
    private: System::Void stay_button_Click(System::Object^  sender, System::EventArgs^  e)
		 {
		  game->Stay();
		  RenderFromGame();
		 }

    // Game - New Game menu item.
    private: System::Void NewGame_item_Click(System::Object^  sender, System::EventArgs^  e)
		 {
		   game->NewGame();
		   RenderFromGame();
		 }

    // Help - About menu item.
    private: System::Void menuItem3_Click_1(System::Object^  sender, System::EventArgs^  e)
		 {
            blackjack::about_box^ about = gcnew blackjack::about_box();
		 about->Show();
		 }

    // Game - undo menu item.
    private: System::Void undo_item_Click(System::Object^  sender, System::EventArgs^  e)
		 {
		   game->Undo();
		   RenderFromGame();
		 }

	private: System::Void bonus_card1_Click(System::Object^  sender, System::EventArgs^  e)
		 {
		  game->ClaimBonus( 0 );
		  RenderFromGame();
		 }

	private: System::Void bonus_card2_Click(System::Object^  sender, System::EventArgs^  e)
		 {
		  game->ClaimBonus( 1 );
		  RenderFromGame();
		 }

	private: System::Void bonus_card3_Click(System::Object^  sender, System::EventArgs^  e)
		 {
		  game->ClaimBonus( 2 );
		  RenderFromGame();
		 }

	private: System::Void bonus_card4_Click(System::Object^  sender, System::EventArgs^  e)
		 {
		  game->ClaimBonus( 3 );
		  RenderFromGame();
		 }

	private: System::Void highscore_menu_Click(System::Object^  sender, System::EventArgs^  e)
		 {
		   blackjack::high_score^ score_table = gcnew blackjack::high_score();
		   score_table->Show();
		 }



};
}


