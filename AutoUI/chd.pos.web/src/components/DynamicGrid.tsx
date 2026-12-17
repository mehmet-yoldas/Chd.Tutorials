import React, { useState, useEffect } from 'react';
import { EntityMetadata, PropertyMetadata } from '../types/metadata';
import { crudService } from '../services/api';

interface DynamicGridProps {
  metadata: EntityMetadata;
  endpoint: string;
  onEdit?: (id: number) => void;
  onDelete?: (id: number) => void;
  canUpdate?: boolean;
  canDelete?: boolean;
}

export const DynamicGrid: React.FC<DynamicGridProps> = ({ metadata, endpoint, onEdit, onDelete, canUpdate = true, canDelete = true }) => {
  const [data, setData] = useState<any[]>([]);
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    let cancelled = false;

    const load = async () => {
      setLoading(true);
      let httpFailures = 0;
      for (let attempt = 0; attempt < 30 && !cancelled; attempt++) {
        try {
          const result = await crudService.getAll(endpoint);
          if (cancelled) return;
          setData(result);
          setLoading(false);
          return;
        } catch (error) {
          console.error('Error loading data:', error);
          const status = (error as { response?: { status?: number } }).response?.status;
          if (status && ++httpFailures >= 3) break;
          await new Promise(resolve => setTimeout(resolve, 1000));
        }
      }

      if (!cancelled) setLoading(false);
    };

    load();
    return () => {
      cancelled = true;
    };
  }, [endpoint]);

  const loadData = async () => {
    setLoading(true);
    try {
      const result = await crudService.getAll(endpoint);
      setData(result);
    } catch (error) {
      console.error('Error loading data:', error);
    } finally {
      setLoading(false);
    }
  };

  const visibleColumns = metadata.properties.filter(p => p.grid && !p.grid.hidden);
  const showEdit = canUpdate && !!onEdit;
  const showDelete = canDelete && !!onDelete;
  const showActions = showEdit || showDelete;

  const handleDelete = async (id: number) => {
    if (!confirm('Are you sure you want to delete this item?')) return;
    
    try {
      await crudService.delete(endpoint, id);
      await loadData();
      if (onDelete) onDelete(id);
    } catch (error) {
      console.error('Error deleting:', error);
    }
  };

  if (loading) return <div style={{ padding: '20px' }}>Loading...</div>;

  return (
    <div style={{ padding: '20px' }}>
      <h2>{metadata.title}</h2>
      <p>{metadata.description}</p>
      
      <div style={{ overflowX: 'auto', marginTop: '20px' }}>
      <table style={{ width: 'max-content', minWidth: '100%', borderCollapse: 'collapse' }}>
        <thead>
          <tr style={{ backgroundColor: '#f5f5f5', borderBottom: '2px solid #ddd' }}>
            {visibleColumns.map((col) => (
              <th key={col.name} style={{ padding: '12px', textAlign: 'left', width: col.grid?.width }}>
                {columnTitle(col)}
              </th>
            ))}
            {showActions && <th style={{ padding: '12px', textAlign: 'right' }}>Actions</th>}
          </tr>
        </thead>
        <tbody>
          {data.map((row, idx) => (
            <tr key={row.id || idx} style={{ borderBottom: '1px solid #eee' }}>
              {visibleColumns.map((col) => {
                const cell = row[col.name.charAt(0).toLowerCase() + col.name.slice(1)];
                return (
                  <td key={col.name} style={{ padding: '12px' }}>
                    {String(col.form?.type || '').toLowerCase() === 'colorpicker'
                      ? <ColorSwatch value={cell} />
                      : formatValue(cell, col)}
                  </td>
                );
              })}
              {showActions && (
              <td style={{ padding: '12px', textAlign: 'right' }}>
                {showEdit && (
                  <button 
                    onClick={() => onEdit!(row.id)} 
                    style={{ marginRight: '8px', padding: '6px 12px', cursor: 'pointer' }}
                  >
                    Edit
                  </button>
                )}
                {showDelete && (
                  <button 
                    onClick={() => handleDelete(row.id)} 
                    style={{ padding: '6px 12px', cursor: 'pointer', backgroundColor: '#ff4444', color: 'white', border: 'none', borderRadius: '4px' }}
                  >
                    Delete
                  </button>
                )}
              </td>
              )}
            </tr>
          ))}
        </tbody>
      </table>
      </div>
      
      {data.length === 0 && (
        <div style={{ padding: '20px', textAlign: 'center', color: '#888' }}>
          No data found
        </div>
      )}
    </div>
  );
};

function ColorSwatch({ value }: { value: unknown }) {
  const color = typeof value === 'string' && value.trim() ? value : '';
  if (!color) return <span />;
  return (
    <span style={{ display: 'inline-flex', alignItems: 'center', gap: '8px' }}>
      <span style={{ width: '28px', height: '18px', borderRadius: '3px', border: '1px solid #ccc', backgroundColor: color }} />
      {color}
    </span>
  );
}

function columnTitle(col: PropertyMetadata): string {
  if (col.form?.label) return col.form.label;
  const spaced = col.name
    .replace(/([a-z])([A-Z])/g, '$1 $2')
    .replace(/^./, letter => letter.toUpperCase());
  return spaced;
}

function formatValue(value: any, col: PropertyMetadata): string {
  if (value == null) return '';
  
  if (col.grid?.format === 'currency') {
    return new Intl.NumberFormat('tr-TR', { style: 'currency', currency: 'TRY' }).format(Number(value));
  }
  
  if (col.type === 'date' && value) {
    return new Date(value).toLocaleDateString();
  }
  
  return String(value);
}
