export class VisibeamError extends Error {
  readonly status: number;
  readonly code: string | undefined;

  constructor(status: number, message: string, code?: string) {
    super(message);
    this.name = 'VisibeamError';
    this.status = status;
    this.code = code;
  }
}

export const failure = async (answer: Response) => {
  const problem = (await answer.json().catch(() => undefined)) as { detail?: string; message?: string; code?: string } | undefined;
  return new VisibeamError(answer.status, problem?.detail ?? problem?.message ?? `The server answered ${answer.status}.`, problem?.code);
};
