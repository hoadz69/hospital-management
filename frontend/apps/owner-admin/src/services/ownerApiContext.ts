const DEFAULT_OWNER_API_ROLE = "OwnerSuperAdmin";

export type OwnerApiContextInput = {
  envOwnerRole?: string;
};

export type OwnerApiContext = {
  ownerRole: string;
};

export function resolveOwnerApiContext(input: OwnerApiContextInput = {}): OwnerApiContext {
  const ownerRole = input.envOwnerRole?.trim() || DEFAULT_OWNER_API_ROLE;

  return {
    ownerRole
  };
}

export const ownerApiContext = resolveOwnerApiContext({
  envOwnerRole: import.meta.env.VITE_OWNER_API_ROLE
});

