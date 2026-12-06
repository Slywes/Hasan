#pragma once

#include "CoreMinimal.h"
#include "GameFramework/PlayerController.h"
#include "GolgeOyuncuKontrol.generated.h"

/**
 * Oyuncu denetleyicisi: fare imleci görünür, kamera klavye / fare ile yönetilir.
 * Tuşlar doğrudan okunur (Enhanced Input varlığı gerekmez): WASD / oklar kaydır, Q / E döndür, tekerlek yakınlaştır.
 * Sonraki adım: ekip seçimi, tıklayarak yürütme, yetenekler, plan modu.
 */
UCLASS()
class GOLGE_API AGolgeOyuncuKontrol : public APlayerController
{
	GENERATED_BODY()

public:
	AGolgeOyuncuKontrol();

protected:
	virtual void BeginPlay() override;
	virtual void PlayerTick(float DeltaTime) override;
};
