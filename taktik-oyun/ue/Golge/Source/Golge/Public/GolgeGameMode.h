#pragma once

#include "CoreMinimal.h"
#include "GameFramework/GameModeBase.h"
#include "GolgeGameMode.generated.h"

/** Oyun kuralı: yukarıdan taktik kamera (AGolgeKameraPawn) ve fareyle komut veren oyuncu denetleyicisi. */
UCLASS()
class GOLGE_API AGolgeGameMode : public AGameModeBase
{
	GENERATED_BODY()

public:
	AGolgeGameMode();
};
