#include "GolgeGameMode.h"
#include "GolgeKameraPawn.h"
#include "GolgeOyuncuKontrol.h"

AGolgeGameMode::AGolgeGameMode()
{
	DefaultPawnClass = AGolgeKameraPawn::StaticClass();
	PlayerControllerClass = AGolgeOyuncuKontrol::StaticClass();
}
