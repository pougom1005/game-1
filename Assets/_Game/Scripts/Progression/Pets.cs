using System;
using DarkFantasy.Data;

namespace DarkFantasy
{
    public sealed partial class ProgressRecord
    {
        // 데려가는 펫의 ID(없으면 빈 문자열)와 다이아로 해금한 펫
        public string petId = "";
        public System.Collections.Generic.List<string> pets = new();
    }

    public static partial class Campaign
    {
        public static PetData Pet { get; private set; }

        public static bool Owns(PetData pet) => pet && (pet.unlockPrice <= 0 || Record.pets.Contains(pet.id));
        static bool Listed(PetData pet) => pet && !string.IsNullOrWhiteSpace(pet.id) && Array.IndexOf(Rules.pets, pet) >= 0;

        static void RestorePet() => Pet = Array.Find(Rules.pets, x => x && x.id == Record.petId && Owns(x));

        // null을 고르면 펫 없이 다닌다.
        public static bool ChoosePet(PetData pet)
        {
            if (!InTown || pet == Pet || pet && (!Listed(pet) || !Owns(pet))) return false;
            Pet = pet;
            Record.petId = pet ? pet.id : "";
            Notify();
            return true;
        }

        public static bool UnlockPet(PetData pet)
        {
            if (!InTown || !Listed(pet) || Owns(pet) || Record.diamonds < pet.unlockPrice) return false;
            Record.diamonds -= pet.unlockPrice;
            Record.pets.Add(pet.id);
            Notify();
            return true;
        }
    }
}
