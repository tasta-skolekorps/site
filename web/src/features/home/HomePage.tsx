import logo from '../../assets/logo.png';
import { useDocumentTitle } from '../../shared/hooks/useDocumentTitle';

export default function HomePage() {
  useDocumentTitle();
  return (
    <div className="hero">
      <img
        src={logo}
        width="323"
        height="309"
        alt="Korpsets logo: en kornett med teksten Tasta Skolekorps, Stavanger, stiftet 1950"
      />
      <h1>Tasta skolekorps</h1>
      <p>Ny nettside er under arbeid.</p>
    </div>
  );
}
