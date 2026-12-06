#include "GolgeOyuncuKontrol.h"
#include "GolgeKameraPawn.h"
#include "Engine/GameViewportClient.h"
#include "Engine/LocalPlayer.h"
#include "InputCoreTypes.h"

AGolgeOyuncuKontrol::AGolgeOyuncuKontrol()
{
	bShowMouseCursor = true;
	bEnableClickEvents = true;
	bEnableMouseOverEvents = true;
	DefaultMouseCursor = EMouseCursor::Default;
}

void AGolgeOyuncuKontrol::BeginPlay()
{
	Super::BeginPlay();
	FInputModeGameAndUI Mod;
	Mod.SetLockMouseToViewportBehavior(EMouseLockMode::DoNotLock);
	Mod.SetHideCursorDuringCapture(false);
	SetInputMode(Mod);
}

void AGolgeOyuncuKontrol::PlayerTick(float DeltaTime)
{
	Super::PlayerTick(DeltaTime);
	AGolgeKameraPawn* Kam = Cast<AGolgeKameraPawn>(GetPawn());
	if (!Kam) return;

	// kaydırma: klavye
	FVector2D Yon(0.f, 0.f);
	if (IsInputKeyDown(EKeys::W) || IsInputKeyDown(EKeys::Up)) Yon.Y += 1.f;
	if (IsInputKeyDown(EKeys::S) || IsInputKeyDown(EKeys::Down)) Yon.Y -= 1.f;
	if (IsInputKeyDown(EKeys::D) || IsInputKeyDown(EKeys::Right)) Yon.X += 1.f;
	if (IsInputKeyDown(EKeys::A) || IsInputKeyDown(EKeys::Left)) Yon.X -= 1.f;

	// kaydırma: ekran kenarı
	float MX = 0.f, MY = 0.f;
	int32 W = 0, H = 0;
	GetViewportSize(W, H);
	if (Kam->KenarPayi > 0.f && W > 0 && GetMousePosition(MX, MY))
	{
		if (MX < Kam->KenarPayi) Yon.X -= 1.f; else if (MX > W - Kam->KenarPayi) Yon.X += 1.f;
		if (MY < Kam->KenarPayi) Yon.Y += 1.f; else if (MY > H - Kam->KenarPayi) Yon.Y -= 1.f;
	}
	Kam->Kaydir(Yon, DeltaTime);

	if (WasInputKeyJustPressed(EKeys::Q)) Kam->Dondur(-45.f);
	if (WasInputKeyJustPressed(EKeys::E)) Kam->Dondur(45.f);
	if (WasInputKeyJustPressed(EKeys::MouseScrollUp)) Kam->Yaklastir(1.f);
	if (WasInputKeyJustPressed(EKeys::MouseScrollDown)) Kam->Yaklastir(-1.f);
}
