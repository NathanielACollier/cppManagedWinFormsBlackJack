#include "stdafx.h"
#include "Form1.h"
#include <windows.h>

using namespace blackjack;



int APIENTRY _tWinMain(HINSTANCE hInstance,
                     HINSTANCE hPrevInstance,
                     LPTSTR    lpCmdLine,
                     int       nCmdShow)
{
	// The shared engine (nac.CardGame.Blackjack) shuffles the deck with its
	// own Random instance, so no C-runtime srand() seeding is needed here.
  System::Threading::Thread::CurrentThread->ApartmentState = System::Threading::ApartmentState::STA;
	Application::Run(gcnew Form1());
	return 0;
}
