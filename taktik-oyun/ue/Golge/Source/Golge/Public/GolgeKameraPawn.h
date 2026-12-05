#pragma once

#include "CoreMinimal.h"
#include "GameFramework/Pawn.h"
#include "GolgeKameraPawn.generated.h"

class USceneComponent;
class USpringArmComponent;
class UCameraComponent;

/**
 * Yukarıdan izometrik taktik kamera. Zeminde kayan bir kök, eğik bir kol ve ucunda kamera.
 * Kaydırma (WASD / oklar / ekran kenarı), 45° döndürme (Q / E), yakınlaştırma (fare tekerleği). Yumuşak geçişli.
 */
UCLASS()
class GOLGE_API AGolgeKameraPawn : public APawn
{
	GENERATED_BODY()

public:
	AGolgeKameraPawn();

	virtual void Tick(float DeltaTime) override;

	UPROPERTY(VisibleAnywhere, BlueprintReadOnly, Category = "Kamera")
	TObjectPtr<USceneComponent> Kok;

	UPROPERTY(VisibleAnywhere, BlueprintReadOnly, Category = "Kamera")
	TObjectPtr<USpringArmComponent> Kol;

	UPROPERTY(VisibleAnywhere, BlueprintReadOnly, Category = "Kamera")
	TObjectPtr<UCameraComponent> Kamera;

	/** Kameranın aşağı bakış açısı (derece, eksi = aşağı). */
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "Kamera")
	float Egim = -55.f;

	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "Kamera")
	float EnYakin = 1200.f;

	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "Kamera")
	float EnUzak = 7000.f;

	/** Saniyede kayma (cm), uzaklıkla ölçeklenir. */
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "Kamera")
	float KaymaHizi = 2600.f;

	/** Ekran kenarına bu kadar piksel yaklaşınca kayar (0 = kapalı). */
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "Kamera")
	float KenarPayi = 10.f;

	void Kaydir(const FVector2D& Yon, float DeltaTime);
	void Dondur(float Derece);
	void Yaklastir(float Miktar);
	void OdaklanAt(const FVector& Nokta);

private:
	float HedefYaw = 45.f;
	float HedefUzaklik = 3200.f;
};
