export interface UserProfile {
  id: string;
  cpf: string;
  nomeCompleto: string;
  email?: string;
  cargo?: string;
  secretaria?: string;
  ativo: boolean;
  roles: string[];
}

export interface MfaChallenge {
  mfaRequired: boolean;
  mfaToken: string;
  demoCode: string;
}

export interface LoginResponse {
  accessToken: string;
  expiresAt: string;
  user: UserProfile;
}

export interface DemoAccount {
  label: string;
  role: string;
  cpf: string;
}

export const DEMO_ACCOUNTS: DemoAccount[] = [
  { label: 'Administrador', role: 'Admin', cpf: '529.982.247-25' },
  { label: 'Contador', role: 'Contador', cpf: '111.444.777-35' },
  { label: 'Pregoeiro', role: 'Pregoeiro', cpf: '390.533.447-05' },
  { label: 'Almoxarife', role: 'Almoxarife', cpf: '153.509.460-56' },
  { label: 'Patrimônio', role: 'Patrimonio', cpf: '714.287.938-60' },
  { label: 'Controle Interno', role: 'ControleInterno', cpf: '045.791.340-10' },
];
