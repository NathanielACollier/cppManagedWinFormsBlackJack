/*
Some things need to be looked at and changed
High score is not being sorted by highest score when displayed in the program
this needs to be changed

*/

#pragma once

using namespace System;
using namespace System::ComponentModel;
using namespace System::Collections;
using namespace System::Windows::Forms;
using namespace System::Data;
using namespace System::Drawing;

// The high-score list is loaded by the shared nac.CardGame.Blackjack engine
// (BlackjackGame::LoadHighScoreEntries), so this form no longer parses the
// save file itself and no longer needs the STL stream includes.

namespace blackjack
{
	/// <summary> 
	/// Summary for high_score
	/// </summary>
	public ref class high_score : public System::Windows::Forms::Form
	{
	public: 
		high_score(void)
		{
			InitializeComponent();
			saveGameList = gcnew System::Collections::Generic::List<nac::CardGame::Blackjack::HighScoreEntry^>();
		}

	// The shared engine's high-score records, loaded from save_game.txt.
	System::Collections::Generic::List<nac::CardGame::Blackjack::HighScoreEntry^>^ saveGameList;

	private: System::Windows::Forms::Label^  high_score_table;

	// Writes the score table to the screen. Same layout as the C# WinForms
	// and Avalonia high-score forms: " date name pscore cscore" followed by
	// two blank lines, per record.
	void write_score_table()
	{
		System::Text::StringBuilder^ buffer = gcnew System::Text::StringBuilder();
		for (int i = 0; i < saveGameList->Count; i++)
		{
			nac::CardGame::Blackjack::HighScoreEntry^ entry = saveGameList[i];
			buffer->Append( L" " );
			buffer->Append( entry->Date );
			buffer->Append( L" " );
			buffer->Append( entry->PlayerName );
			buffer->Append( L" " );
			buffer->Append( entry->PlayerScore );
			buffer->Append( L" " );
			buffer->Append( entry->ComputerScore );
			buffer->Append( L"\n\n\n" );
		}
		high_score_table->Text = buffer->ToString();
	}

	// Loads the saved games via the shared engine and writes the score table.
	void load_save_game()
	{
		saveGameList = nac::CardGame::Blackjack::BlackjackGame::LoadHighScoreEntries();
		write_score_table(); // write the score table to the screen
	}

    protected: 
		// Moved cleanup to destructor
		~high_score()
		{
			if (components) delete components;
		}
    private: System::Windows::Forms::Label^  label1;
	private: System::Windows::Forms::Label^  label2;
	private: System::Windows::Forms::Label^  label3;
	private: System::Windows::Forms::Label^  label4;

	private:
		/// <summary>
		/// Required designer variable.
        /// </summary>
		System::ComponentModel::Container^ components;

		/// <summary>
		/// Required method for Designer support - do not modify
		/// the contents of this method with the code editor.
		/// </summary>
		void InitializeComponent(void)
		{
        this->label1 = (gcnew System::Windows::Forms::Label());
			this->label2 = (gcnew System::Windows::Forms::Label());
			this->label3 = (gcnew System::Windows::Forms::Label());
			this->label4 = (gcnew System::Windows::Forms::Label());
			this->high_score_table = (gcnew System::Windows::Forms::Label());
			this->SuspendLayout();
			// 
			// label1
			// 
            this->label1->Font = (gcnew System::Drawing::Font(L"Microsoft Sans Serif", 9.75F, System::Drawing::FontStyle::Bold, System::Drawing::GraphicsUnit::Point, 
				(System::Byte)0));
			this->label1->Location = System::Drawing::Point(176, 8);
			this->label1->Name = L"label1";
			this->label1->Size = System::Drawing::Size(176, 32);
			this->label1->TabIndex = 0;
			this->label1->Text = L"Player Name";
			this->label1->TextAlign = System::Drawing::ContentAlignment::MiddleCenter;
			// 
			// label2
			// 
            this->label2->Font = (gcnew System::Drawing::Font(L"Microsoft Sans Serif", 9.75F, System::Drawing::FontStyle::Bold, System::Drawing::GraphicsUnit::Point, 
				(System::Byte)0));
			this->label2->Location = System::Drawing::Point(352, 8);
			this->label2->Name = L"label2";
			this->label2->Size = System::Drawing::Size(176, 32);
			this->label2->TabIndex = 1;
			this->label2->Text = L"Player Score";
			this->label2->TextAlign = System::Drawing::ContentAlignment::MiddleCenter;
			// 
			// label3
			// 
            this->label3->Font = (gcnew System::Drawing::Font(L"Microsoft Sans Serif", 9.75F, System::Drawing::FontStyle::Bold, System::Drawing::GraphicsUnit::Point, 
				(System::Byte)0));
			this->label3->Location = System::Drawing::Point(528, 8);
			this->label3->Name = L"label3";
			this->label3->Size = System::Drawing::Size(176, 32);
			this->label3->TabIndex = 2;
			this->label3->Text = L"Computer Score";
			this->label3->TextAlign = System::Drawing::ContentAlignment::MiddleCenter;
			// 
			// label4
			// 
            this->label4->Font = (gcnew System::Drawing::Font(L"Microsoft Sans Serif", 9.75F, System::Drawing::FontStyle::Bold, System::Drawing::GraphicsUnit::Point, 
				(System::Byte)0));
			this->label4->Location = System::Drawing::Point(0, 8);
			this->label4->Name = L"label4";
			this->label4->Size = System::Drawing::Size(176, 32);
			this->label4->TabIndex = 3;
			this->label4->Text = L"Date";
			this->label4->TextAlign = System::Drawing::ContentAlignment::MiddleCenter;
			// 
			// high_score_table
			// 
            this->high_score_table->Location = System::Drawing::Point(31, 55);
			this->high_score_table->Name = L"high_score_table";
			this->high_score_table->Size = System::Drawing::Size(659, 372);
			this->high_score_table->TabIndex = 4;
			// 
			// high_score
			// 
			this->AutoScaleBaseSize = System::Drawing::Size(5, 13);
			this->ClientSize = System::Drawing::Size(704, 441);
			this->Controls->Add(this->high_score_table);
			this->Controls->Add(this->label4);
			this->Controls->Add(this->label3);
			this->Controls->Add(this->label2);
			this->Controls->Add(this->label1);
            this->Name = L"high_score";
			this->Text = L"SV Blackjack High Score List";
			this->Load += gcnew System::EventHandler(this, &high_score::high_score_Load);
			this->ResumeLayout(false);

		}		
    private: System::Void high_score_Load(System::Object^ sender, System::EventArgs^ e) 
			 {
			   load_save_game();
			 }
};
}
