#include "GolgeKameraPawn.h"
#include "Components/SceneComponent.h"
#include "GameFramework/SpringArmComponent.h"
#include "Camera/CameraComponent.h"

AGolgeKameraPawn::AGolgeKameraPawn()
{
	PrimaryActorTick.bCanEverTick = true;

	Kok = CreateDefaultSubobject<USceneComponent>(TEXT("Kok"));
	RootComponent = Kok;

	Kol = CreateDefaultSubobject<USpringArmComponent>(TEXT("Kol"));
	Kol->SetupAttachment(Kok);
	Kol->bDoCollisionTest = false;
	Kol->bInheritPitch = false;
	Kol->bInheritYaw = false;
	Kol->bInheritRoll = false;
	Kol->TargetArmLength = HedefUzaklik;
	Kol->SetRelativeRotation(FRotator(Egim, HedefYaw, 0.f));

	Kamera = CreateDefaultSubobject<UCameraComponent>(TEXT("Kamera"));
	Kamera->SetupAttachment(Kol, USpringArmComponent::SocketName);
	Kamera->FieldOfView = 35.f;
}

void AGolgeKameraPawn::Tick(float DeltaTime)
{
	Super::Tick(DeltaTime);
	const float K = 1.f - FMath::Exp(-10.f * DeltaTime);
	const FRotator R = Kol->GetRelativeRotation();
	const float Yaw = FMath::Lerp(R.Yaw, R.Yaw + FMath::FindDeltaAngleDegrees(R.Yaw, HedefYaw), K);
	Kol->SetRelativeRotation(FRotator(Egim, Yaw, 0.f));
	Kol->TargetArmLength = FMath::Lerp(Kol->TargetArmLength, HedefUzaklik, K);
}

void AGolgeKameraPawn::Kaydir(const FVector2D& Yon, float DeltaTime)
{
	if (Yon.IsNearlyZero()) return;
	const float Yaw = Kol->GetRelativeRotation().Yaw;
	const FVector Ileri = FRotator(0.f, Yaw, 0.f).Vector();
	const FVector Sag = FRotator(0.f, Yaw + 90.f, 0.f).Vector();
	const float Olcek = Kol->TargetArmLength / 3200.f;
	const FVector2D Y = Yon.GetSafeNormal();
	AddActorWorldOffset((Ileri * Y.Y + Sag * Y.X) * KaymaHizi * Olcek * DeltaTime);
}

void AGolgeKameraPawn::Dondur(float Derece) { HedefYaw += Derece; }

void AGolgeKameraPawn::Yaklastir(float Miktar) { HedefUzaklik = FMath::Clamp(HedefUzaklik - Miktar * 350.f, EnYakin, EnUzak); }

void AGolgeKameraPawn::OdaklanAt(const FVector& Nokta) { SetActorLocation(FVector(Nokta.X, Nokta.Y, GetActorLocation().Z)); }
