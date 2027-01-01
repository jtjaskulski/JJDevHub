export function created(response: Response): boolean {
  return response.status === 201 || response.status === 200 || response.status === 204;
}
