const messages: Record<string, string> = {
  password_required: 'Skriv inn et passord.',
  wrong_password: 'Feil passord. Prøv igjen.',
  too_many_attempts:
    'For mange innloggingsforsøk. Vent et minutt og prøv igjen.',
  unavailable: 'Vi får ikke kontakt med serveren. Prøv igjen senere.',
};

export function loginErrorMessage(code: string) {
  return messages[code] ?? 'Innloggingen mislyktes. Prøv igjen.';
}
