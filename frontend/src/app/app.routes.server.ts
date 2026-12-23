import { RenderMode, ServerRoute } from '@angular/ssr';

// O access token só existe no navegador (memória), então as páginas logadas
// são renderizadas no cliente. O login é estático e pode ser pré-renderizado.
export const serverRoutes: ServerRoute[] = [
  { path: 'login', renderMode: RenderMode.Prerender },
  { path: '**', renderMode: RenderMode.Client },
];
